using EGift.Api.Data;
using EGift.Api.Documentation;
using EGift.Api.Responses;
using EGift.Api.Security;
using EGift.Api.Services;
using EGift.Api.Services.Interfaces;
using EGift.Api.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MySql.Data.MySqlClient;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    options.SuppressMapClientErrors = true;
    options.InvalidModelStateResponseFactory = ApiErrors.Validation;
});
builder.Services.AddOpenApi(ApiOpenApi.Configure);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

// For local Docker development, reuse Compose's password when no connection string was configured.
if (builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("Default")))
{
    var passwordFile = new[]
    {
        Path.Combine(builder.Environment.ContentRootPath, ".egift-docker", "mysql-app-password"),
        Path.Combine(builder.Environment.ContentRootPath, "..", ".egift-docker", "mysql-app-password")
    }.FirstOrDefault(File.Exists);
    if (passwordFile is not null)
    {
        var dockerConnection = new MySqlConnectionStringBuilder
        {
            Server = "127.0.0.1", Port = 3308, Database = "egift_dev", UserID = "egift_app",
            Password = File.ReadAllText(passwordFile).Trim()
        };
        builder.Configuration["ConnectionStrings:Default"] = dockerConnection.ConnectionString;
    }
}

var connectionString = builder.Configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("ConnectionStrings:Default is required.");
var issuer = builder.Configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer is required.");
var audience = builder.Configuration["Jwt:Audience"] ?? throw new InvalidOperationException("Jwt:Audience is required.");
var secret = builder.Configuration["Jwt:SigningKey"] ?? throw new InvalidOperationException("Jwt:SigningKey is required.");
var keyBytes = Convert.FromBase64String(secret);
if (keyBytes.Length < 32) throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 bytes.");
// Keep CHAR(36) values as strings, matching the API's public IDs.
var mysql = new MySqlConnectionStringBuilder(connectionString) { OldGuids = true };
builder.Services.AddDbContext<AppDbContext>(options => options.UseMySQL(mysql.ConnectionString));
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton(new PaymentSimulation(builder.Environment.IsDevelopment() &&
    builder.Configuration.GetValue<bool>("Assessment:SimulatePayments")));
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<AccountSeeder>();
builder.Services.AddScoped<DatabaseInitializer>();
builder.Services.AddScoped<IEgiftService, EgiftService>();
builder.Services.AddScoped<IPaymentMethodService, PaymentMethodService>();
builder.Services.AddScoped<IQuoteService, QuoteService>();
builder.Services.AddScoped<ITicketBatchService, TicketBatchService>();
builder.Services.AddScoped<TicketIssuer>();
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IMerchantPromoService, MerchantPromoService>();
builder.Services.AddSingleton<PromoCodeProtector>(_ => new PromoCodeProtector(
    Convert.FromBase64String(builder.Configuration["Promo:LookupKey"] ?? throw new InvalidOperationException("Promo:LookupKey required")),
    Convert.FromBase64String(builder.Configuration["Promo:EncryptionKey"] ?? throw new InvalidOperationException("Promo:EncryptionKey required"))));

builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, ct) =>
    {
        var response = context.HttpContext.Response;
        response.StatusCode = StatusCodes.Status429TooManyRequests;
        await response.WriteAsJsonAsync(ApiErrors.Create(context.HttpContext, response.StatusCode,
            "TOO_MANY_REQUESTS", "Too many requests. Try again in a minute."), ct);
    };
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy("merchant-promo", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.SubjectId() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = issuer,
        ValidateAudience = true,
        ValidAudience = audience,
        ValidateLifetime = true,
        RequireExpirationTime = true,
        ClockSkew = TimeSpan.Zero,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
        ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }
    };
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(app.Environment.IsDevelopment());
    await scope.ServiceProvider.GetRequiredService<AccountSeeder>().SeedAsync();
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseStatusCodePages(async context =>
{
    var httpContext = context.HttpContext;
    var statusCode = httpContext.Response.StatusCode;
    await httpContext.Response.WriteAsJsonAsync(ApiErrors.Create(httpContext, statusCode),
        httpContext.RequestAborted);
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

app.Run();
