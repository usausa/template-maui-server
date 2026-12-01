namespace Template.MobileServer.Web.Telemetry;

using Google.Protobuf;
using Google.Protobuf.Reflection;

using RpcBadRequest = Google.Rpc.BadRequest;
using RpcStatus = Google.Rpc.Status;

internal sealed class OtlpStatusResult : IResult, IStatusCodeHttpResult, IContentTypeHttpResult
{
    private static readonly JsonFormatter Formatter = new(JsonFormatter.Settings.Default.WithTypeRegistry(TypeRegistry.FromMessages(RpcBadRequest.Descriptor)));

    public int StatusCode { get; }

    int? IStatusCodeHttpResult.StatusCode => StatusCode;

    public string ContentType { get; }

    public RpcStatus Status { get; }

    public OtlpStatusResult(int statusCode, string contentType, RpcStatus status)
    {
        StatusCode = statusCode;
        ContentType = contentType;
        Status = status;
    }

    public Task ExecuteAsync(HttpContext httpContext)
    {
        var body = ContentType == OtlpHttpEndpoints.JsonContentType ? Encoding.UTF8.GetBytes(Formatter.Format(Status)) : Status.ToByteArray();
        httpContext.Response.StatusCode = StatusCode;
        httpContext.Response.ContentType = ContentType;
        httpContext.Response.ContentLength = body.Length;
        return httpContext.Response.Body.WriteAsync(body, httpContext.RequestAborted).AsTask();
    }
}
