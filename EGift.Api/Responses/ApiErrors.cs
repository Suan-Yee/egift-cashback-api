using System.Diagnostics;
using System.Text.Json;
using EGift.Api.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace EGift.Api.Responses;

internal static class ApiErrors
{
    public static ErrorResponse Create(
        HttpContext context,
        int statusCode,
        string? code = null,
        string? message = null,
        IReadOnlyDictionary<string, string[]>? errors = null)
    {
        var (defaultCode, defaultMessage) = statusCode switch
        {
            StatusCodes.Status400BadRequest => ("INVALID_INPUT", "The request is invalid."),
            StatusCodes.Status401Unauthorized => ("UNAUTHENTICATED", "Authentication is required."),
            StatusCodes.Status403Forbidden => ("FORBIDDEN", "Access is denied."),
            StatusCodes.Status404NotFound => ("NOT_FOUND", "The requested resource was not found."),
            StatusCodes.Status405MethodNotAllowed => ("METHOD_NOT_ALLOWED", "The HTTP method is not allowed."),
            StatusCodes.Status409Conflict => ("CONFLICT", "The request conflicts with the current resource state."),
            StatusCodes.Status415UnsupportedMediaType => ("UNSUPPORTED_MEDIA_TYPE", "The request media type is not supported."),
            _ when statusCode >= 500 => ("SERVER_ERROR", "An unexpected server error occurred."),
            _ => ("REQUEST_FAILED", "The request could not be completed.")
        };
        var traceId = statusCode >= 500 ? Activity.Current?.Id ?? context.TraceIdentifier : null;
        if (statusCode >= 500)
            return new ErrorResponse(defaultCode, defaultMessage, null, traceId);
        return new ErrorResponse(code ?? defaultCode, message ?? defaultMessage, errors, traceId);
    }

    public static IActionResult Validation(ActionContext context)
    {
        var errors = context.ModelState
            .Where(field => field.Value is { Errors.Count: > 0 })
            .GroupBy(field => CamelCasePath(field.Key), StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.SelectMany(field => field.Value!.Errors)
                    .Select(error => error.Exception is not null || string.IsNullOrEmpty(error.ErrorMessage)
                        ? "The value is invalid."
                        : error.ErrorMessage)
                    .ToArray(),
                StringComparer.Ordinal);
        var response = Create(context.HttpContext, StatusCodes.Status400BadRequest, "VALIDATION_FAILED",
            "One or more validation errors occurred.", errors);
        return new BadRequestObjectResult(response);
    }

    private static string CamelCasePath(string key)
    {
        var path = key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key;
        return string.Join('.', path.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
    }
}
