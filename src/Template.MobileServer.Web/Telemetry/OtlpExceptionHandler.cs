namespace Template.MobileServer.Web.Telemetry;

using Microsoft.AspNetCore.Diagnostics;

public sealed class OtlpExceptionHandler : IExceptionHandler
{
    private const string UnexpectedErrorMessage = "An unexpected error occurred.";

    private ILogger<OtlpExceptionHandler> Logger { get; }

    public OtlpExceptionHandler(ILogger<OtlpExceptionHandler> logger)
    {
        Logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (!httpContext.Request.Path.StartsWithSegments(OtlpHttpEndpoints.PathPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (exception is BadHttpRequestException badRequest)
        {
            await OtlpHttpEndpoints.CreateError(httpContext.Request, badRequest.StatusCode, badRequest.Message).ExecuteAsync(httpContext);
            return true;
        }

        Logger.ErrorUnhandledException(exception);

        await OtlpHttpEndpoints.CreateError(httpContext.Request, StatusCodes.Status500InternalServerError, UnexpectedErrorMessage).ExecuteAsync(httpContext);
        return true;
    }
}
