using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using EGift.Api.Contracts;
using EGift.Api.Data;
using EGift.Api.Models;
using EGift.Api.Models.Enums;
using EGift.Api.Security;
using EGift.Api.Services.Interfaces;
using EGift.Api.Validation;
using Microsoft.EntityFrameworkCore;

namespace EGift.Api.Services;

public sealed class TicketBatchService(AppDbContext db, TicketIssuer ticketIssuer) : ITicketBatchService
{
    private const int MaximumBatchSize = 1000;

    public async Task<ServiceResult<TicketBatchResponse>> Create(CreateTicketBatchRequest request, string? subject, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.EgiftPublicId) || request.EgiftPublicId.Length > 36)
            return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, "Invalid gift ID.");
        if (request.IdempotencyKey is not { } key || !Regex.IsMatch(key, @"\A[A-Za-z0-9_-]{1,64}\z"))
            return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, "Invalid idempotency key.");
        if (request.Recipients is null || request.Recipients.Count is < 1 or > MaximumBatchSize)
            return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, $"Provide between 1 and {MaximumBatchSize} recipient entries.");
        if (request.Recipients.Any(r => r is null || r.Quantity is < 1 or > MaximumBatchSize || !InternationalPhone.IsValid(r.Phone)))
            return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, $"Each recipient needs a valid international phone number and a quantity between 1 and {MaximumBatchSize}.");

        var total = request.Recipients.Sum(r => r.Quantity);
        if (total > MaximumBatchSize)
            return ServiceResult<TicketBatchResponse>.Fail(ServiceError.InvalidInput, $"Maximum {MaximumBatchSize} tickets per batch.");

        var adminId = await db.Users.Where(x => x.PublicId == subject && x.Role == UserRole.Admin)
            .Select(x => (long?)x.Id).SingleOrDefaultAsync(ct);
        if (adminId is null) return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Forbidden);

        var json = JsonSerializer.Serialize(request.Recipients);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(request.EgiftPublicId + "\n" + json));
        var prior = await FindBatch(adminId.Value, key, ct);
        if (prior is not null) return Replay(prior, hash);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var now = DateTime.UtcNow;
        var matchingGift = db.Egifts.Where(x => x.PublicId == request.EgiftPublicId);
        var stockUpdated = await matchingGift.TakeStock(total, now, ct);

        // A concurrent request can commit while this request waits on the gift row.
        prior = await FindBatch(adminId.Value, key, ct);
        if (prior is not null) return Replay(prior, hash);
        if (stockUpdated == 0)
        {
            if (!await matchingGift.AnyAsync(ct))
                return ServiceResult<TicketBatchResponse>.Fail(ServiceError.NotFound, "eGift not found.");
            return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Conflict, "Gift unavailable or insufficient stock.");
        }

        var gift = await matchingGift.AsNoTracking().SingleAsync(ct);
        var batch = new TicketBatch
        {
            EgiftId = gift.Id,
            RequestHash = hash,
            Total = total,
            IdempotencyKey = key,
            CreatedBy = adminId.Value,
            CreatedAt = now
        };

        db.TicketBatches.Add(batch);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsDuplicateKey("uq_batches_idem"))
        {
            await tx.RollbackAsync(ct);
            prior = await FindBatch(adminId.Value, key, ct);
            if (prior is null) throw;
            return Replay(prior, hash);
        }

        var codes = PromoCodeGenerator.GenerateUnique(total);
        var index = 0;
        foreach (var recipient in request.Recipients)
        {
            for (var i = 0; i < recipient.Quantity; i++)
            {
                var ticket = ticketIssuer.Create(gift.Id, recipient.Phone, gift.Amount, gift.ExpiryDate,
                    now, codes[index++]);
                ticket.BatchId = batch.Id;
                db.Tickets.Add(ticket);
            }
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsTicketCollision())
        {
            return ServiceResult<TicketBatchResponse>.Fail(ServiceError.Conflict,
                "Ticket issuance encountered a duplicate ticket identifier. Retry with the same idempotency key.");
        }

        await tx.CommitAsync(ct);
        return Completed(batch);
    }

    private Task<TicketBatch?> FindBatch(long adminId, string key, CancellationToken ct) =>
        db.TicketBatches.AsNoTracking().SingleOrDefaultAsync(batch => batch.CreatedBy == adminId && batch.IdempotencyKey == key, ct);

    private static ServiceResult<TicketBatchResponse> Replay(TicketBatch batch, byte[] hash) =>
        CryptographicOperations.FixedTimeEquals(batch.RequestHash, hash)
            ? Completed(batch)
            : ServiceResult<TicketBatchResponse>.Fail(ServiceError.Conflict, "This idempotency key was already used with a different batch request.");

    private static ServiceResult<TicketBatchResponse> Completed(TicketBatch batch) =>
        ServiceResult<TicketBatchResponse>.Success(new(batch.PublicId, "COMPLETED", batch.Total));
}
