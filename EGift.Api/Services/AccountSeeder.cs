using EGift.Api.Data;
using EGift.Api.Models;
using EGift.Api.Models.Enums;
using EGift.Api.Validation;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace EGift.Api.Services;

public sealed class AccountSeeder(AppDbContext db, IConfiguration configuration, ILogger<AccountSeeder> logger)
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        var accounts = new[] { (Key: "Admin", Role: UserRole.Admin), (Key: "Merchant", Role: UserRole.Merchant) }
            .Select(x => new SeedAccount(x.Role, configuration[$"Seed:{x.Key}:Name"],
                configuration[$"Seed:{x.Key}:Phone"], configuration[$"Seed:{x.Key}:Password"]))
            .Where(x => !string.IsNullOrWhiteSpace(x.Name) && !string.IsNullOrWhiteSpace(x.Phone) && !string.IsNullOrWhiteSpace(x.Password))
            .ToList();
        if (accounts.Count == 0) return;

        // MySQL named locks belong to the connection, which must stay open until release.
        await db.Database.OpenConnectionAsync(ct);
        var connection = db.Database.GetDbConnection();
        var locked = false;
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT GET_LOCK('egift_seed_accounts', 30)";
            locked = Convert.ToInt32(await command.ExecuteScalarAsync(ct)) == 1;
            if (!locked) throw new InvalidOperationException("Could not acquire the startup account seed lock.");

            foreach (var account in accounts)
            {
                if (await db.Users.AnyAsync(u => u.Role == account.Role, ct)) continue;
                var name = account.Name!.Trim();
                var phone = account.Phone!;
                var password = account.Password!;
                if (name.Length > 100 || !InternationalPhone.IsValid(phone) ||
                    string.IsNullOrWhiteSpace(password) || password.Length is < 8 or > 128)
                {
                    logger.LogWarning("Skipping {Role} seed account because its settings are invalid.", account.Role);
                    continue;
                }
                if (await db.Users.AnyAsync(u => u.Phone == phone, ct))
                {
                    logger.LogWarning("Skipping {Role} seed account because its phone belongs to another user.", account.Role);
                    continue;
                }
                var user = new User { Name = name, Phone = phone, Role = account.Role };
                user.PasswordHash = AuthService.Hasher.HashPassword(user, password);
                db.Users.Add(user);
                try { await db.SaveChangesAsync(ct); }
                catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
                {
                    // A regular registration may have claimed this phone while seeding.
                    db.Entry(user).State = EntityState.Detached;
                    logger.LogWarning("Skipping {Role} seed account because a unique account value is already in use.", account.Role);
                }
            }
        }
        finally
        {
            try
            {
                if (locked)
                {
                    using var release = connection.CreateCommand();
                    release.CommandText = "SELECT RELEASE_LOCK('egift_seed_accounts')";
                    await release.ExecuteScalarAsync(CancellationToken.None);
                }
            }
            finally { await db.Database.CloseConnectionAsync(); }
        }
    }

    private sealed record SeedAccount(UserRole Role, string? Name, string? Phone, string? Password);
}
