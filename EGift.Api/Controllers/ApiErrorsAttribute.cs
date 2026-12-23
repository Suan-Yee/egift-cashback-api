using EGift.Api.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace EGift.Api.Controllers;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class ApiErrorsAttribute(params int[] statusCodes) : Attribute, IActionModelConvention
{
    public void Apply(ActionModel action)
    {
        foreach (var statusCode in statusCodes.Append(StatusCodes.Status500InternalServerError).Distinct())
            action.Filters.Add(new ProducesResponseTypeAttribute<ErrorResponse>(statusCode));
    }
}
