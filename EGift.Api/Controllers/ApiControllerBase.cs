using System.Text.Json;
using EGift.Api.Contracts;
using EGift.Api.Responses;
using EGift.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EGift.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected ObjectResult Success<T>(T data, string message, int statusCode = StatusCodes.Status200OK) =>
        StatusCode(statusCode, SuccessBody(data, message));

    protected ObjectResult Respond<T>(
        ServiceResult<T> result, string message, int statusCode = StatusCodes.Status200OK) where T : class =>
        result.Succeeded ? Success(result.Value, message, statusCode) : Failure(result.Failure);

    protected CreatedAtActionResult CreatedResponse<T>(string action, object routeValues, T data, string message) =>
        CreatedAtAction(action, routeValues, SuccessBody(data, message));

    protected ObjectResult Failure(ServiceFailure failure)
    {
        var statusCode = failure.Error switch
        {
            ServiceError.InvalidInput => StatusCodes.Status400BadRequest,
            ServiceError.Unauthenticated => StatusCodes.Status401Unauthorized,
            ServiceError.Forbidden => StatusCodes.Status403Forbidden,
            ServiceError.NotFound => StatusCodes.Status404NotFound,
            ServiceError.Conflict => StatusCodes.Status409Conflict,
            ServiceError.InvalidConfiguration => StatusCodes.Status500InternalServerError,
            _ => throw new ArgumentOutOfRangeException(nameof(failure))
        };
        if (statusCode >= 500)
        {
            var logger = HttpContext.RequestServices.GetRequiredService<ILogger<ApiControllerBase>>();
            logger.LogError("Service failure {Error}: {Message}. Trace ID {TraceId}",
                failure.Error, failure.Message,
                System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier);
        }
        return StatusCode(statusCode, ApiErrors.Create(HttpContext, statusCode,
            JsonNamingPolicy.SnakeCaseUpper.ConvertName(failure.Error.ToString()), failure.Message));
    }

    private static ApiResponse<T> SuccessBody<T>(T data, string message) =>
        new(true, message, data, DateTime.UtcNow);
}
