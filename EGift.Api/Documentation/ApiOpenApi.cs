using EGift.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace EGift.Api.Documentation;

internal static class ApiOpenApi
{
    public static void Configure(OpenApiOptions options)
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "EGift Cashback API";
            document.Info.Description = "Manage eGifts, purchase and issue cashback tickets, and verify or redeem promo codes.";
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Use the access token returned by login or refresh. It expires after 15 minutes."
            };
            document.Components.SecuritySchemes["RefreshCookie"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Cookie,
                Name = AuthController.RefreshCookie,
                Description = "Secure, HttpOnly cookie set by login and rotated by refresh. Send it over HTTPS."
            };
            return Task.CompletedTask;
        });

        options.AddOperationTransformer((operation, context, _) =>
        {
            var action = context.Description.ActionDescriptor;
            var metadata = action.EndpointMetadata;
            var authorization = metadata.OfType<IAuthorizeData>().ToArray();
            if (authorization.Length > 0 && !metadata.OfType<IAllowAnonymous>().Any())
            {
                operation.Security = [new() { [new("Bearer", context.Document)] = [] }];
                var roles = authorization.Select(item => item.Roles).Where(roles => !string.IsNullOrWhiteSpace(roles));
                var requiredRoles = string.Join(" and ", roles);
                if (requiredRoles.Length > 0)
                    operation.Description = $"Required role: {requiredRoles}.";
            }

            foreach (var status in new[] { "429", "500" })
            {
                if (operation.Responses?.TryGetValue(status, out var response) == true &&
                    response.Content?.ContainsKey("application/json") == true)
                {
                    foreach (var mediaType in response.Content.Keys.Where(type => type != "application/json").ToArray())
                        response.Content.Remove(mediaType);
                }
            }

            switch (context.Description.RelativePath)
            {
                case "api/auth/login":
                    operation.Description = "Returns an access token and sets the secure refresh cookie. Limited to 10 requests per minute per IP.";
                    break;
                case "api/auth/refresh":
                    operation.Security = [new() { [new("RefreshCookie", context.Document)] = [] }];
                    operation.Description = "Send the refresh cookie from login. A successful response returns a new access token and rotates the cookie.";
                    break;
                case "api/auth/logout":
                    operation.Security = [new() { [new("RefreshCookie", context.Document)] = [] }, new()];
                    operation.Description = "Revokes the refresh session and clears the cookie. Returns 200 even without a valid session.";
                    break;
                case "api/egifts" when context.Description.HttpMethod == "GET":
                case "api/orders/history":
                case "api/tickets":
                    operation.Description += " Pagination uses skip (0 or greater, default 0) and take (1 to 100, default 50).";
                    if (context.Description.RelativePath == "api/tickets")
                        operation.Description += " Set status to used or unused to filter the results.";
                    break;
                case "api/orders/checkout":
                    operation.Description += " Buy type is SELF or GIFT. Quantity must be 1 to 1,000. For SELF, omit recipient details. For GIFT, provide the recipient name and an international phone number different from the buyer's.";
                    break;
                case "api/orders/{publicId}/pay":
                    operation.Description += " Finalizes the order using assessment payment simulation. Requires Assessment:SimulatePayments in Development.";
                    break;
                case "api/ticket-batches":
                    operation.Description += " Supply recipient phone numbers in international format. The combined quantity must be 1 to 1,000 tickets.";
                    break;
                case "api/tickets/{publicId}":
                    operation.Description = "Returns ticket details when the recipient phone matches the signed-in account's phone.";
                    break;
                case "api/merchant/promo-codes/verify":
                case "api/merchant/promo-codes/redeem":
                    operation.Description += " A promo code has six digits followed by five letters. Verify and redeem share a limit of 30 requests per minute per merchant.";
                    break;
                case "api/tickets/{publicId}/qr":
                    operation.Description = "Returns the ticket QR image when the recipient phone matches the signed-in account's phone.";
                    if (operation.Responses?["200"].Content is { } content)
                        content["image/png"] = new OpenApiMediaType
                        {
                            Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
                        };
                    break;
            }

            return Task.CompletedTask;
        });
    }
}
