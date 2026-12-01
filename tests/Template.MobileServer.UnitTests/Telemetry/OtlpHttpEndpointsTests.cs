namespace Template.MobileServer.Telemetry;

using System.IO.Compression;
using System.Text;

using Google.Protobuf;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Logging.Abstractions;

using OpenTelemetry.Proto.Collector.Logs.V1;
using OpenTelemetry.Proto.Logs.V1;

using Template.MobileServer.Web.Telemetry;

using RpcBadRequest = Google.Rpc.BadRequest;
using RpcStatus = Google.Rpc.Status;

public sealed class OtlpHttpEndpointsTests
{
    private const int Limit = 1024 * 1024;

    [Fact]
    public async Task ReceiveAcceptsProtobuf()
    {
        // Arrange
        var request = CreateRequest(CreateMessage().ToByteArray());
        var received = default(ExportLogsServiceRequest);

        // Act
        var result = await OtlpHttpEndpoints.ReceiveAsync(request, Limit, ExportLogsServiceRequest.Parser, x =>
        {
            received = x;
            return ValueTask.FromResult(new ExportLogsServiceResponse());
        }, NullLogger.Instance);

        // Assert
        var content = Assert.IsType<FileContentHttpResult>(result);
        Assert.Equal(OtlpHttpEndpoints.ProtobufContentType, content.ContentType);
        Assert.Equal(2, received?.ResourceLogs[0].ScopeLogs[0].LogRecords.Count);
    }

    [Theory]
    [InlineData("application/x-protobuf; charset=binary")]
    [InlineData("Application/X-Protobuf")]
    public async Task ReceiveAcceptsProtobufMediaType(string contentType)
    {
        // Arrange
        var request = CreateRequest(CreateMessage().ToByteArray(), contentType);

        // Act
        var result = await OtlpHttpEndpoints.ReceiveAsync(request, Limit, ExportLogsServiceRequest.Parser, static _ => ValueTask.FromResult(new ExportLogsServiceResponse()), NullLogger.Instance);

        // Assert
        Assert.IsType<FileContentHttpResult>(result);
    }

    [Fact]
    public async Task ReceiveAcceptsGzip()
    {
        // Arrange
        using var compressed = new MemoryStream();
        await using (var gzip = new GZipStream(compressed, CompressionMode.Compress, true))
        {
            CreateMessage().WriteTo(gzip);
        }

        var request = CreateRequest(compressed.ToArray());
        request.Headers.ContentEncoding = "gzip";
        var received = default(ExportLogsServiceRequest);

        // Act
        var result = await OtlpHttpEndpoints.ReceiveAsync(request, Limit, ExportLogsServiceRequest.Parser, x =>
        {
            received = x;
            return ValueTask.FromResult(new ExportLogsServiceResponse());
        }, NullLogger.Instance);

        // Assert
        Assert.IsType<FileContentHttpResult>(result);
        Assert.Equal(2, received?.ResourceLogs[0].ScopeLogs[0].LogRecords.Count);
    }

    [Theory]
    [InlineData("application/json", Limit, new byte[] { 0x7b, 0x7d }, StatusCodes.Status415UnsupportedMediaType, OtlpHttpEndpoints.JsonContentType)]
    [InlineData("text/plain", Limit, new byte[] { 0x78 }, StatusCodes.Status415UnsupportedMediaType, OtlpHttpEndpoints.ProtobufContentType)]
    [InlineData(OtlpHttpEndpoints.ProtobufContentType, 1, new byte[] { 0x0a, 0x00 }, StatusCodes.Status413PayloadTooLarge, OtlpHttpEndpoints.ProtobufContentType)]
    [InlineData(OtlpHttpEndpoints.ProtobufContentType, Limit, new byte[] { 0xff, 0xff, 0xff }, StatusCodes.Status400BadRequest, OtlpHttpEndpoints.ProtobufContentType)]
    public async Task ReceiveRejectsInvalidRequest(string contentType, int limit, byte[] body, int statusCode, string responseContentType)
    {
        // Arrange
        var request = CreateRequest(body, contentType);

        // Act
        var result = await OtlpHttpEndpoints.ReceiveAsync(request, limit, ExportLogsServiceRequest.Parser, static _ => ValueTask.FromResult(new ExportLogsServiceResponse()), NullLogger.Instance);

        // Assert
        var error = Assert.IsType<OtlpStatusResult>(result);
        Assert.Equal(statusCode, error.StatusCode);
        Assert.Equal(responseContentType, error.ContentType);
        Assert.NotEmpty(error.Status.Message);
    }

    [Fact]
    public async Task ReceiveReturnsBadRequestDetail()
    {
        // Arrange
        var request = CreateRequest([0xff, 0xff, 0xff]);

        // Act
        var result = await OtlpHttpEndpoints.ReceiveAsync(request, Limit, ExportLogsServiceRequest.Parser, static _ => ValueTask.FromResult(new ExportLogsServiceResponse()), NullLogger.Instance);

        // Assert
        var error = Assert.IsType<OtlpStatusResult>(result);
        var detail = Assert.Single(error.Status.Details).Unpack<RpcBadRequest>();
        Assert.NotEmpty(Assert.Single(detail.FieldViolations).Description);
    }

    [Fact]
    public async Task ReceiveReturnsServiceUnavailableOnStorageError()
    {
        // Arrange
        var request = CreateRequest(CreateMessage().ToByteArray());

        // Act
        var result = await OtlpHttpEndpoints.ReceiveAsync<ExportLogsServiceRequest, ExportLogsServiceResponse>(request, Limit, ExportLogsServiceRequest.Parser, static _ => throw new IOException("Disk full."), NullLogger.Instance);

        // Assert
        var error = Assert.IsType<OtlpStatusResult>(result);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, error.StatusCode);
        Assert.Equal(OtlpHttpEndpoints.ProtobufContentType, error.ContentType);
    }

    [Fact]
    public async Task StatusResultWritesProtobuf()
    {
        // Arrange
        var context = CreateContext();
        var result = new OtlpStatusResult(StatusCodes.Status400BadRequest, OtlpHttpEndpoints.ProtobufContentType, new RpcStatus { Message = "message" });

        // Act
        await result.ExecuteAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal(OtlpHttpEndpoints.ProtobufContentType, context.Response.ContentType);
        Assert.Equal("message", RpcStatus.Parser.ParseFrom(ReadBody(context)).Message);
    }

    [Fact]
    public async Task StatusResultWritesJson()
    {
        // Arrange
        var context = CreateContext();
        var result = new OtlpStatusResult(StatusCodes.Status415UnsupportedMediaType, OtlpHttpEndpoints.JsonContentType, new RpcStatus { Message = "message" });

        // Act
        await result.ExecuteAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status415UnsupportedMediaType, context.Response.StatusCode);
        Assert.Equal(OtlpHttpEndpoints.JsonContentType, context.Response.ContentType);
        Assert.Equal("message", RpcStatus.Parser.ParseJson(Encoding.UTF8.GetString(ReadBody(context))).Message);
    }

    private static HttpRequest CreateRequest(byte[] body, string contentType = OtlpHttpEndpoints.ProtobufContentType)
    {
        var context = new DefaultHttpContext { Request = { Method = HttpMethods.Post, ContentType = contentType, Body = new MemoryStream(body) } };
        return context.Request;
    }

    private static DefaultHttpContext CreateContext() =>
        new() { Response = { Body = new MemoryStream() } };

    private static byte[] ReadBody(HttpContext context) =>
        ((MemoryStream)context.Response.Body).ToArray();

    private static ExportLogsServiceRequest CreateMessage() =>
        new()
        {
            ResourceLogs = { new ResourceLogs { ScopeLogs = { new ScopeLogs { LogRecords = { new LogRecord(), new LogRecord() } } } } }
        };
}
