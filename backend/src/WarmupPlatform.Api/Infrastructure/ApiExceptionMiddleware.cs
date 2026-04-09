using System.Net;
using System.Text.Json;
using WarmupPlatform.Shared;

namespace WarmupPlatform.Api.Infrastructure;

public sealed class ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ApiException exception)
        {
            logger.LogWarning(exception, "Handled API exception {Code}", exception.Code);
            context.Response.StatusCode = (int)exception.StatusCode;
            context.Response.ContentType = "application/json";
            await JsonSerializer.SerializeAsync(context.Response.Body, ApiEnvelope<object>.Failure(exception.Code, exception.Message));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unhandled exception");
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/json";
            await JsonSerializer.SerializeAsync(context.Response.Body, ApiEnvelope<object>.Failure("INTERNAL_ERROR", "An unexpected error occurred."));
        }
    }
}
