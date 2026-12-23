using EGift.Api.Contracts;
using EGift.Api.Data;
using EGift.Api.Models;
using EGift.Api.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System.Security.Cryptography;
using System.Data;
using EGift.Api.Services.Interfaces;

namespace EGift.Api.Services;

public sealed class AuthService(AppDbContext db, JwtTokenService jwt) : IAuthService
{
    private static readonly PasswordHasher<User> Hasher = new();
    private static readonly User DummyUser = new();
    private static readonly string DummyHash = Hasher.HashPassword(DummyUser, "not-a-real-password");

    public async Task<ServiceResult<RegisterResponse>> Register(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return ServiceResult<RegisterResponse>.Fail(ServiceError.InvalidInput, "Name is required.");
        var phone = request.Phone.Trim();
        if (await db.Set<User>().AnyAsync(u => u.Phone == phone)) return ServiceResult<RegisterResponse>.Fail(ServiceError.Conflict, "An account with this phone number already exists.");
        var user = new User { Name = request.Name.Trim(), Phone = phone };
        user.PasswordHash = Hasher.HashPassword(user, request.Password);
        db.Set<User>().Add(user);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 }) { return ServiceResult<RegisterResponse>.Fail(ServiceError.Conflict, "An account with this phone number already exists."); }
        return ServiceResult<RegisterResponse>.Success(new RegisterResponse(user.PublicId));
    }

    public async Task<ServiceResult<AuthTokens>> Login(LoginRequest request)
    {
        var user = await db.Set<User>().SingleOrDefaultAsync(u => u.Phone == request.Phone.Trim());
        var check = Hasher.VerifyHashedPassword(user ?? DummyUser, user?.PasswordHash ?? DummyHash, request.Password);
        if (user is null || check == PasswordVerificationResult.Failed) return ServiceResult<AuthTokens>.Fail(ServiceError.Unauthenticated, "Invalid phone number or password.");
        if (check == PasswordVerificationResult.SuccessRehashNeeded) { user.PasswordHash = Hasher.HashPassword(user, request.Password); user.UpdatedAt = DateTime.UtcNow; }
        var now = DateTime.UtcNow;
        var raw = RandomNumberGenerator.GetBytes(32);
        var token = new RefreshToken { UserId = user.Id, TokenHash = SHA256.HashData(raw), CreatedAt = now, ExpiresAt = now.AddDays(7) };
        db.Set<RefreshToken>().Add(token);
        await db.SaveChangesAsync();
        return ServiceResult<AuthTokens>.Success(new AuthTokens(jwt.CreateAccessToken(user), WebEncoders.Base64UrlEncode(raw), 900, token.ExpiresAt));
    }

    public async Task<ServiceResult<AuthTokens>> Refresh(string refreshToken)
    {
        byte[] raw;
        try { raw = WebEncoders.Base64UrlDecode(refreshToken); }
        catch (FormatException) { return ServiceResult<AuthTokens>.Fail(ServiceError.Unauthenticated, "The refresh session is invalid or expired. Sign in again."); }
        if (raw.Length != 32) return ServiceResult<AuthTokens>.Fail(ServiceError.Unauthenticated, "The refresh session is invalid or expired. Sign in again.");
        var hash = SHA256.HashData(raw);
        var old = await db.Set<RefreshToken>().AsNoTracking().SingleOrDefaultAsync(t => t.TokenHash == hash);
        if (old is null) return ServiceResult<AuthTokens>.Fail(ServiceError.Unauthenticated, "The refresh session is invalid or expired. Sign in again.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        var now = DateTime.UtcNow;
        var claimed = await db.Set<RefreshToken>()
        .Where(t => t.Id == old.Id && t.RevokedAt == null && t.ExpiresAt > now)
        .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));
        if (claimed != 1)
        {
            await RevokeReplacements(old.Id, old.UserId, now);
            await tx.CommitAsync();
            return ServiceResult<AuthTokens>.Fail(ServiceError.Unauthenticated, "The refresh session is invalid or expired. Sign in again.");
        }
        var user = await db.Set<User>().SingleOrDefaultAsync(u => u.Id == old.UserId);
        if (user is null) return ServiceResult<AuthTokens>.Fail(ServiceError.Unauthenticated, "The refresh session is invalid or expired. Sign in again.");
        var startedAt = await FindSessionStart(old);
        if (startedAt is null || startedAt.Value.AddDays(30) <= now)
            return ServiceResult<AuthTokens>.Fail(ServiceError.Unauthenticated, "The refresh session is invalid or expired. Sign in again.");
        var nextRaw = RandomNumberGenerator.GetBytes(32);
        var sessionExpires = startedAt.Value.AddDays(30);
        var next = new RefreshToken { UserId = user.Id, TokenHash = SHA256.HashData(nextRaw), CreatedAt = now, ExpiresAt = now.AddDays(7) < sessionExpires ? now.AddDays(7) : sessionExpires };
        db.Set<RefreshToken>().Add(next);
        await db.SaveChangesAsync();
        await db.Set<RefreshToken>().Where(t => t.Id == old.Id)
        .ExecuteUpdateAsync(s => s.SetProperty(t => t.ReplacedById, next.Id));
        await tx.CommitAsync();
        return ServiceResult<AuthTokens>.Success(new AuthTokens(jwt.CreateAccessToken(user), WebEncoders.Base64UrlEncode(nextRaw), 900, next.ExpiresAt));
    }

    private async Task<DateTime?> FindSessionStart(RefreshToken token)
    {
        var visited = new HashSet<long> { token.Id };
        var currentId = token.Id;
        var createdAt = token.CreatedAt;
        while (true)
        {
            var previous = await db.RefreshTokens.AsNoTracking()
                .Where(t => t.UserId == token.UserId && t.ReplacedById == currentId)
                .Select(t => new { t.Id, t.CreatedAt }).SingleOrDefaultAsync();
            if (previous is null) return createdAt;
            if (!visited.Add(previous.Id)) return null;
            currentId = previous.Id;
            createdAt = previous.CreatedAt;
        }
    }

    private async Task RevokeReplacements(long tokenId, long userId, DateTime now)
    {
        var visited = new HashSet<long>();
        long? currentId = tokenId;
        while (currentId is { } id && visited.Add(id))
        {
            // Lock each link before reading it so concurrent rotation cannot escape revocation.
            await db.RefreshTokens.Where(t => t.Id == id && t.UserId == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, t => t.RevokedAt ?? now));
            currentId = await db.RefreshTokens.AsNoTracking()
                .Where(t => t.Id == id && t.UserId == userId)
                .Select(t => t.ReplacedById).SingleOrDefaultAsync();
        }
    }
}
