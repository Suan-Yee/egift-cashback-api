using EGift.Api.Contracts;
using EGift.Api.Data;
using EGift.Api.Models;
using EGift.Api.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using System.Security.Cryptography;

namespace EGift.Api.Services;

public sealed class AuthService(AppDbContext db, JwtTokenService jwt)
{
    private static readonly PasswordHasher<User> Hasher = new();
    private static readonly User DummyUser = new();
    private static readonly string DummyHash = Hasher.HashPassword(DummyUser, "not-a-real-password");

    public async Task<ServiceResult<RegisterResponse>> Register(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return ServiceResult<RegisterResponse>.Fail(ServiceError.InvalidInput);
        var phone = request.Phone.Trim();
        if (await db.Set<User>().AnyAsync(u => u.Phone == phone)) return ServiceResult<RegisterResponse>.Fail(ServiceError.Conflict);
        var user = new User { Name = request.Name.Trim(), Phone = phone };
        user.PasswordHash = Hasher.HashPassword(user, request.Password);
        db.Set<User>().Add(user);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 }) { return ServiceResult<RegisterResponse>.Fail(ServiceError.Conflict); }
        return ServiceResult<RegisterResponse>.Success(new RegisterResponse(user.PublicId));
    }

    public async Task<ServiceResult<TokenResponse>> Login(LoginRequest request)
    {
        var user = await db.Set<User>().SingleOrDefaultAsync(u => u.Phone == request.Phone.Trim());
        var check = Hasher.VerifyHashedPassword(user ?? DummyUser, user?.PasswordHash ?? DummyHash, request.Password);
        if (user is null || check == PasswordVerificationResult.Failed) return ServiceResult<TokenResponse>.Fail(ServiceError.Unauthenticated);
        if (check == PasswordVerificationResult.SuccessRehashNeeded) { user.PasswordHash = Hasher.HashPassword(user, request.Password); user.UpdatedAt = DateTime.UtcNow; }
        var now = DateTime.UtcNow;
        var raw = RandomNumberGenerator.GetBytes(32);
        var token = new RefreshToken { UserId = user.Id, TokenHash = SHA256.HashData(raw), FamilyStartedAt = now, CreatedAt = now, ExpiresAt = now.AddDays(7) };
        db.Set<RefreshToken>().Add(token);
        await db.SaveChangesAsync();
        return ServiceResult<TokenResponse>.Success(new TokenResponse(jwt.CreateAccessToken(user), WebEncoders.Base64UrlEncode(raw), 900, token.ExpiresAt));
    }

    public async Task<ServiceResult<TokenResponse>> Refresh(RefreshRequest request)
    {
        byte[] raw;
        try { raw = WebEncoders.Base64UrlDecode(request.RefreshToken); }
        catch (FormatException) { return ServiceResult<TokenResponse>.Fail(ServiceError.Unauthenticated); }
        if (raw.Length != 32) return ServiceResult<TokenResponse>.Fail(ServiceError.Unauthenticated);
        var hash = SHA256.HashData(raw);
        var old = await db.Set<RefreshToken>().AsNoTracking().SingleOrDefaultAsync(t => t.TokenHash == hash);
        if (old is null) return ServiceResult<TokenResponse>.Fail(ServiceError.Unauthenticated);
        await using var tx = await db.Database.BeginTransactionAsync();
        var now = DateTime.UtcNow;
        var claimed = await db.Set<RefreshToken>()
        .Where(t => t.Id == old.Id && t.RevokedAt == null && t.ExpiresAt > now && t.FamilyStartedAt > now.AddDays(-30))
        .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));
        if (claimed != 1)
        {
            await db.Set<RefreshToken>().Where(t => t.FamilyId == old.FamilyId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));
            await tx.CommitAsync();
            return ServiceResult<TokenResponse>.Fail(ServiceError.Unauthenticated);
        }
        var user = await db.Set<User>().SingleOrDefaultAsync(u => u.Id == old.UserId);
        if (user is null) return ServiceResult<TokenResponse>.Fail(ServiceError.Unauthenticated);
        var nextRaw = RandomNumberGenerator.GetBytes(32);
        var next = new RefreshToken { UserId = user.Id, FamilyId = old.FamilyId, FamilyStartedAt = old.FamilyStartedAt, TokenHash = SHA256.HashData(nextRaw), CreatedAt = now, ExpiresAt = now.AddDays(7) < old.FamilyStartedAt.AddDays(30) ? now.AddDays(7) : old.FamilyStartedAt.AddDays(30) };
        db.Set<RefreshToken>().Add(next);
        await db.SaveChangesAsync();
        await db.Set<RefreshToken>().Where(t => t.Id == old.Id)
        .ExecuteUpdateAsync(s => s.SetProperty(t => t.ReplacedById, next.Id));
        await tx.CommitAsync();
        return ServiceResult<TokenResponse>.Success(new TokenResponse(jwt.CreateAccessToken(user), WebEncoders.Base64UrlEncode(nextRaw), 900, next.ExpiresAt));
    }
}
