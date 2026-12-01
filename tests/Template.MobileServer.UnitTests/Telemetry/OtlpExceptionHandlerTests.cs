namespace Template.MobileServer.Telemetry;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

using Template.MobileServer.Web.Telemetry;

using RpcStatus = Google.Rpc.Status;

public sealed class OtlpExceptionHandlerTests
{
    [Fact]
    public async Task UnexpectedExceptionReturnsStatus()
    {
        // Arrange
        var handler = new OtlpExceptionHandler(NullLogger<OtlpExceptionHandler>.Instance);
        var context = CreateContext("/v1/logs");

        // Act
        var handled = await handler.TryHandleAsync(context, new InvalidOperationException("Failed."), TestContext.Current.CancellationToken);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal(OtlpHttpEndpoints.ProtobufContentType, context.Response.ContentType);
        Assert.NotEmpty(RpcStatus.Parser.ParseFrom(ReadBody(context)).Message);
    }

    [Fact]
    public async Task BadHttpRequestUsesStatusCode()
    {
        // Arrange
        var handler = new OtlpExceptionHandler(NullLogger<OtlpExceptionHandler>.Instance);
        var context = CreateContext("/v1/traces");

        // Act
        var handled = await handler.TryHandleAsync(context, new BadHttpRequestException("Unexpected end of request content.", StatusCodes.Status400BadRequest), TestContext.Current.CancellationToken);

        // Assert
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal("Unexpected end of request content.", RpcStatus.Parser.ParseFrom(ReadBody(context)).Message);
    }

    [Fact]
    public async Task OtherPathIsNotHandled()
    {
        // Arrange
        var handler = new OtlpExceptionHandler(NullLogger<OtlpExceptionHandler>.Instance);
        var context = CreateContext("/api/data");

        // Act
        var handled = await handler.TryHandleAsync(context, new InvalidOperationException("Failed."), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(handled);
    }

    private static DefaultHttpContext CreateContext(string path) =>
        new() { Request = { Method = HttpMethods.Post, Path = path, ContentType = OtlpHttpEndpoints.ProtobufContentType }, Response = { Body = new MemoryStream() } };

    private static byte[] ReadBody(HttpContext context) =>
        ((MemoryStream)context.Response.Body).ToArray();
}
