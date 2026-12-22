using EGift.Api.Data;
using EGift.Api.Security;
using EGift.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MySql.Data.MySqlClient;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("ConnectionStrings:Default is required.");
var issuer = builder.Configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer is required.");
var audience = builder.Configuration["Jwt:Audience"] ?? throw new InvalidOperationException("Jwt:Audience is required.");
var secret = builder.Configuration["Jwt:SigningKey"] ?? throw new InvalidOperationException("Jwt:SigningKey is required.");
var keyBytes = Convert.FromBase64String(secret);
if (keyBytes.Length < 32) throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 bytes.");
// Keep CHAR(36) values as strings, matching the API's public IDs and token family IDs.
var mysql = new MySqlConnectionStringBuilder(connectionString) { OldGuids = true };
builder.Services.AddDbContext<AppDbContext>(options => options.UseMySQL(mysql.ConnectionString));
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<EgiftService>();
builder.Services.AddScoped<PaymentMethodService>();
builder.Services.AddScoped<QuoteService>();
builder.Services.AddScoped<TicketBatchService>();
builder.Services.AddScoped<TicketService>();
builder.Services.AddSingleton<PromoCodeProtector>(_ => new PromoCodeProtector(
    Convert.FromBase64String(builder.Configuration["Promo:LookupKey"] ?? throw new InvalidOperationException("Promo:LookupKey required")),
    Convert.FromBase64String(builder.Configuration["Promo:EncryptionKey"] ?? throw new InvalidOperationException("Promo:EncryptionKey required"))));

builder.Services.AddAuthorization();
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

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
