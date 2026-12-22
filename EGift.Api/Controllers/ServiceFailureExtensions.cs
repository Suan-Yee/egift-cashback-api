using EGift.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EGift.Api.Controllers;

internal static class ServiceFailureExtensions
{
    public static IActionResult ToActionResult(this ServiceFailure failure, ControllerBase controller) =>
        failure.Error switch
        {
            ServiceError.InvalidInput => failure.Message is null
                ? controller.BadRequest()
                : controller.BadRequest(failure.Message),
            ServiceError.Unauthenticated => controller.Unauthorized(),
            ServiceError.Forbidden => controller.Forbid(),
            ServiceError.NotFound => controller.NotFound(),
            ServiceError.Conflict => failure.Message is null
                ? controller.Conflict()
                : controller.Conflict(failure.Message),
            ServiceError.InvalidConfiguration => controller.Problem(detail: failure.Message),
            _ => throw new ArgumentOutOfRangeException(nameof(failure))
        };
}
