using EGift.Api.Contracts;
using EGift.Api.Data;
using Microsoft.EntityFrameworkCore;
using EGift.Api.Models;
using EGift.Api.Models.Enums;
using EGift.Api.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using EGift.Api.Services.Interfaces;
using EGift.Api.Validation;
using System.Data;

namespace EGift.Api.Services;

public sealed class TicketBatchService(AppDbContext db, PromoCodeProtector protector) : ITicketBatchService
{
    public async Task<ServiceResult<TicketBatchResponse>> Create(CreateTicketBatchRequest request, string? subject, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.EgiftPublicId) || request.EgiftPublicId.Length > 36) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, "Invalid gift ID.");
        if (!Regex.IsMatch(request.IdempotencyKey ?? "", "^[A-Za-z0-9_-]{1,64}$")) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, "Invalid idempotency key.");
        if (request.Recipients is null || request.Recipients.Count is < 1 or > 1000) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, "Provide between 1 and 1000 recipient entries.");
        if (request.Recipients.Any(r => r is null || r.Quantity is < 1 or > 1000 || !InternationalPhone.IsValid(r.Phone))) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, "Each recipient needs a valid international phone number with its country code and a quantity between 1 and 1000.");
        var total = request.Recipients.Sum(r => r.Quantity);
        if (total > 1000) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, "Maximum 1000 tickets per batch.");
        var adminId = await db.Users.Where(x => x.PublicId == subject && x.Role == UserRole.Admin).Select(x => (long?)x.Id).SingleOrDefaultAsync(ct);
        if (adminId is null) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Unauthenticated);
        var json = JsonSerializer.Serialize(request.Recipients);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(request.EgiftPublicId + "\n" + json));
        var prior = await db.TicketBatches.AsNoTracking().SingleOrDefaultAsync(x => x.CreatedBy == adminId.Value && x.IdempotencyKey == request.IdempotencyKey, ct);
        if (prior is not null && !CryptographicOperations.FixedTimeEquals(prior.RequestHash, hash)) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Conflict, "This idempotency key was already used with a different batch request.");
        if (prior is not null) return ServiceResult<TicketBatchResponse>.Success(new TicketBatchResponse(prior.PublicId, EnumText.Format(prior.Status), prior.Total));
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var stockUpdated = await db.Egifts
            .Where(x => x.PublicId == request.EgiftPublicId && x.Status == EgiftStatus.Active &&
                x.ExpiryDate >= today && x.Quantity - x.Sold >= total)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Sold, x => x.Sold + total)
                .SetProperty(x => x.UpdatedAt, now), ct);

        // Another request may have completed while the stock update waited for the row lock.
        prior = await db.TicketBatches.AsNoTracking().SingleOrDefaultAsync(x => x.CreatedBy == adminId.Value && x.IdempotencyKey == request.IdempotencyKey, ct);
        if (prior is not null)
        {
            if (!CryptographicOperations.FixedTimeEquals(prior.RequestHash, hash))
                return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Conflict, "This idempotency key was already used with a different batch request.");
            return ServiceResult<TicketBatchResponse>.Success(new TicketBatchResponse(prior.PublicId, EnumText.Format(prior.Status), prior.Total));
        }
        if (stockUpdated == 0)
        {
            if (!await db.Egifts.AnyAsync(x => x.PublicId == request.EgiftPublicId, ct))
                return ServiceResult<TicketBatchResponse>.Fail(ServiceError.NotFound, "eGift not found.");
            return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Conflict, "Gift unavailable or insufficient stock.");
        }
        var gift = await db.Egifts.AsNoTracking().SingleAsync(x => x.PublicId == request.EgiftPublicId, ct);
        var batch = new TicketBatch
        {
            EgiftId = gift.Id,
            RecipientsJson = json,
            FaceValue = gift.Amount,
            ExpiryDate = gift.ExpiryDate,
            RequestHash = hash,
            Total = total,
            Status = TicketBatchStatus.Completed,
            Attempts = 1,
            IdempotencyKey = request.IdempotencyKey!,
            CreatedBy = adminId.Value,
            CreatedAt = now,
            CompletedAt = now
        };
        db.TicketBatches.Add(batch);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Conflict, "eGift stock changed. Retrieve the latest availability and retry."); }
        catch (DbUpdateException ex) when (ex.InnerException is MySql.Data.MySqlClient.MySqlException { Number: 1062 }) { return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Conflict, "The batch could not be completed. Retry with the same idempotency key."); }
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
                    Status = TicketStatus.Active,
                    CreatedAt = now
                });
            }
        }
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateException ex) when (ex.InnerException is MySql.Data.MySqlClient.MySqlException { Number: 1062 }) { return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Conflict, "The batch could not be completed. Retry with the same idempotency key."); }
        await tx.CommitAsync(ct);
        return ServiceResult<TicketBatchResponse>.Success(new TicketBatchResponse(batch.PublicId, EnumText.Format(batch.Status), batch.Total));
    }
}
