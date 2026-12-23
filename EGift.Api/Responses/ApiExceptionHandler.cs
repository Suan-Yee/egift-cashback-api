using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;

namespace EGift.Api.Responses;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var statusCode = exception is BadHttpRequestException badRequest
            ? badRequest.StatusCode
            : StatusCodes.Status500InternalServerError;
        var response = ApiErrors.Create(context, statusCode);
        logger.LogError(exception, "Request failed with status {StatusCode}. Trace ID {TraceId}",
            statusCode, response.TraceId ?? Activity.Current?.Id ?? context.TraceIdentifier);

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(response, cancellationToken);
        return true;
    }
}
