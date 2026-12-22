using EGift.Api.Contracts;
using EGift.Api.Data;
using Microsoft.EntityFrameworkCore;
using EGift.Api.Models;
using EGift.Api.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EGift.Api.Services;

public sealed class TicketBatchService(AppDbContext db, PromoCodeProtector protector)
{
    public async Task<ServiceResult<TicketBatchResponse>> Create(CreateTicketBatchRequest request, string? subject, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.EgiftPublicId) || request.EgiftPublicId.Length > 36) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, "Invalid gift ID.");
        if (!Regex.IsMatch(request.IdempotencyKey ?? "", "^[A-Za-z0-9_-]{1,64}$")) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, "Invalid idempotency key.");
        if (request.Recipients is null || request.Recipients.Count is < 1 or > 1000) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, "Invalid recipients.");
        if (request.Recipients.Any(r => r is null || r.Quantity is < 1 or > 1000 || !Regex.IsMatch(r.Phone ?? "", @"^\+[1-9][0-9]{1,13}$"))) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, "Invalid recipient.");
        var total = request.Recipients.Sum(r => r.Quantity);
        if (total > 1000) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, "Maximum 1000 tickets per batch.");
        var adminId = await db.Users.Where(x => x.PublicId == subject && x.Role == "ADMIN").Select(x => (long?)x.Id).SingleOrDefaultAsync(ct);
        if (adminId is null) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Unauthenticated);
        var json = JsonSerializer.Serialize(request.Recipients);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(request.EgiftPublicId + "\n" + json));
        var prior = await db.TicketBatches.AsNoTracking().SingleOrDefaultAsync(x => x.CreatedBy == adminId.Value && x.IdempotencyKey == request.IdempotencyKey, ct);
        if (prior is not null && !CryptographicOperations.FixedTimeEquals(prior.RequestHash, hash)) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Conflict, "Idempotency key reused.");
        if (prior is not null) return ServiceResult<TicketBatchResponse>.Success(new TicketBatchResponse(prior.PublicId, prior.Status, prior.Total));
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var gift = await db.Egifts.SingleOrDefaultAsync(x => x.PublicId == request.EgiftPublicId, ct);
        if (gift is null) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.NotFound);
        var now = DateTime.UtcNow;
        if (gift.Status != "ACTIVE" || gift.ExpiryDate < DateOnly.FromDateTime(now) || gift.Quantity - gift.Sold < total) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Conflict, "Gift unavailable or insufficient stock.");
        gift.Sold += total;
        gift.Version++;
        gift.UpdatedAt = now;
        var batch = new TicketBatch
        {
            EgiftId = gift.Id,
            RecipientsJson = json,
            FaceValue = gift.Amount,
            ExpiryDate = gift.ExpiryDate,
            RequestHash = hash,
            Total = total,
            Status = "COMPLETED",
            Attempts = 1,
            IdempotencyKey = request.IdempotencyKey!,
            CreatedBy = adminId.Value,
            CreatedAt = now,
            CompletedAt = now
        };
        db.TicketBatches.Add(batch);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Conflict, "Stock changed; retry."); }
        catch (DbUpdateException ex) when (ex.InnerException is MySql.Data.MySqlClient.MySqlException { Number: 1062 }) { return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Conflict, "Unique value conflict; retry."); }
        var codes = PromoCodeGenerator.GenerateUnique(total);
        var index = 0;
        foreach (var recipient in request.Recipients)
        {
            for (var i = 0; i < recipient.Quantity; i++)
            {
                var code = codes[index++];
                db.Tickets.Add(new Ticket
                {
                    EgiftId = gift.Id,
                    BatchId = batch.Id,
                    OwnerPhone = recipient.Phone,
                    CardNo = Convert.ToHexString(RandomNumberGenerator.GetBytes(8)),
                    PromoLookup = protector.Lookup(code),
                    PromoEnc = protector.Encrypt(code),
                    FaceValue = gift.Amount,
                    ExpiryDate = gift.ExpiryDate,
                    Status = "ACTIVE",
                    CreatedAt = now
                });
            }
        }
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateException ex) when (ex.InnerException is MySql.Data.MySqlClient.MySqlException { Number: 1062 }) { return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Conflict, "Unique value conflict; retry."); }
        await tx.CommitAsync(ct);
        return ServiceResult<TicketBatchResponse>.Success(new TicketBatchResponse(batch.PublicId, batch.Status, batch.Total));
    }
}
