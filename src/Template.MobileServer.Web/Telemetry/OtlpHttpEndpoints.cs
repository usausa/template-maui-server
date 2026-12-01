namespace Template.MobileServer.Web.Telemetry;

using System.IO.Compression;

using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;

using OpenTelemetry.Proto.Collector.Logs.V1;
using OpenTelemetry.Proto.Collector.Metrics.V1;
using OpenTelemetry.Proto.Collector.Trace.V1;

using Template.MobileServer.Web.Application.Context;
using Template.MobileServer.Web.Infrastructure.Routing;

using RpcBadRequest = Google.Rpc.BadRequest;
using RpcStatus = Google.Rpc.Status;

public static class OtlpHttpEndpoints
{
    public const string PathPrefix = "/v1";

    public const string ProtobufContentType = "application/x-protobuf";

    public const string JsonContentType = "application/json";

    private const string UnsupportedMediaTypeMessage = "The content type must be application/x-protobuf.";

    private const string InvalidBodyMessage = "The request body cannot be decoded.";

    private const string StorageUnavailableMessage = "Telemetry storage is unavailable.";

    private const int BufferSize = 81920;

    //--------------------------------------------------------------------------------
    // Mapping
    //--------------------------------------------------------------------------------

    public static void MapOtlpHttpEndpoints(this WebApplication app, int port)
    {
        app.MapPost("/v1/traces", HandleTracesAsync).RequirePort(port).AddEndpointFilter<ServiceContextEndpointFilter>().ExcludeFromDescription();
        app.MapPost("/v1/metrics", HandleMetricsAsync).RequirePort(port).AddEndpointFilter<ServiceContextEndpointFilter>().ExcludeFromDescription();
        app.MapPost("/v1/logs", HandleLogsAsync).RequirePort(port).AddEndpointFilter<ServiceContextEndpointFilter>().ExcludeFromDescription();
    }

    //--------------------------------------------------------------------------------
    // Handler
    //--------------------------------------------------------------------------------

    private static Task<IResult> HandleTracesAsync(HttpRequest request, OtlpReceiver receiver, TelemetryReceiverOption option, ILogger<OtlpReceiver> log) =>
        ReceiveAsync(request, option.MaxReceiveMessageSize, ExportTraceServiceRequest.Parser, receiver.ReceiveAsync, log);

    private static Task<IResult> HandleMetricsAsync(HttpRequest request, OtlpReceiver receiver, TelemetryReceiverOption option, ILogger<OtlpReceiver> log) =>
        ReceiveAsync(request, option.MaxReceiveMessageSize, ExportMetricsServiceRequest.Parser, receiver.ReceiveAsync, log);

    private static Task<IResult> HandleLogsAsync(HttpRequest request, OtlpReceiver receiver, TelemetryReceiverOption option, ILogger<OtlpReceiver> log) =>
        ReceiveAsync(request, option.MaxReceiveMessageSize, ExportLogsServiceRequest.Parser, receiver.ReceiveAsync, log);

    internal static async Task<IResult> ReceiveAsync<TRequest, TResponse>(HttpRequest request, int limit, MessageParser<TRequest> parser, Func<TRequest, ValueTask<TResponse>> receive, ILogger log)
        where TRequest : IMessage<TRequest>
        where TResponse : IMessage
    {
        if (!IsMediaType(request, ProtobufContentType))
        {
            return CreateError(request, StatusCodes.Status415UnsupportedMediaType, UnsupportedMediaTypeMessage);
        }

        TRequest message;
        try
        {
            var body = await ReadBodyAsync(request, limit);
            if (body is null)
            {
                return CreateError(request, StatusCodes.Status413PayloadTooLarge, $"The request body exceeds {limit} bytes.");
            }

            message = parser.ParseFrom(body);
        }
        catch (Exception ex) when (ex is InvalidProtocolBufferException or InvalidDataException)
        {
            log.WarnTelemetryRequestInvalid(ex.Message);
            var detail = new RpcBadRequest { FieldViolations = { new RpcBadRequest.Types.FieldViolation { Description = ex.Message } } };
            return CreateError(request, StatusCodes.Status400BadRequest, InvalidBodyMessage, detail);
        }

        try
        {
            var response = await receive(message);
            return TypedResults.Bytes(response.ToByteArray(), ProtobufContentType);
        }
        catch (Exception ex) when (OtlpReceiver.IsStorageError(ex))
        {
            return CreateError(request, StatusCodes.Status503ServiceUnavailable, StorageUnavailableMessage);
        }
    }

    //--------------------------------------------------------------------------------
    // Error
    //--------------------------------------------------------------------------------

    internal static OtlpStatusResult CreateError(HttpRequest request, int statusCode, string message, IMessage? detail = null)
    {
        var status = new RpcStatus { Message = message };
        if (detail is not null)
        {
            status.Details.Add(Any.Pack(detail));
        }

        return new OtlpStatusResult(statusCode, IsMediaType(request, JsonContentType) ? JsonContentType : ProtobufContentType, status);
    }

    //--------------------------------------------------------------------------------
    // Helper
    //--------------------------------------------------------------------------------

    private static bool IsMediaType(HttpRequest request, string mediaType) =>
        request.GetTypedHeaders().ContentType?.MediaType.Equals(mediaType, StringComparison.OrdinalIgnoreCase) == true;

    private static async Task<byte[]?> ReadBodyAsync(HttpRequest request, int limit)
    {
        if (!String.Equals(request.Headers.ContentEncoding, "gzip", StringComparison.OrdinalIgnoreCase))
        {
            return await ReadAsync(request.Body, limit, request.HttpContext.RequestAborted);
        }

        await using var gzip = new GZipStream(request.Body, CompressionMode.Decompress, true);
        return await ReadAsync(gzip, limit, request.HttpContext.RequestAborted);
    }

    private static async Task<byte[]?> ReadAsync(Stream stream, int limit, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[BufferSize];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > limit)
            {
                return null;
            }

            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }

        return buffer.ToArray();
    }
}
