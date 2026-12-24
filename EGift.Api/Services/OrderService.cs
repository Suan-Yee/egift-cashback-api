using System.Data;
using System.Security.Cryptography;
using EGift.Api.Contracts;
using EGift.Api.Data;
using EGift.Api.Models;
using EGift.Api.Models.Enums;
using EGift.Api.Security;
using EGift.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace EGift.Api.Services;

public sealed class OrderService(AppDbContext db, PromoCodeProtector protector) : IOrderService
{
    public async Task<ServiceResult<OrderResponse>> Checkout(CheckoutRequest request, string? subject, CancellationToken ct)
    {
        var buyer = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.PublicId == subject, ct);
        if (buyer is null) return ServiceResult<OrderResponse>.Fail(ServiceError.Unauthenticated);
        if (!EnumText.TryParse<OrderBuyType>(request.BuyType, out var buyType))
            return ServiceResult<OrderResponse>.Fail(ServiceError.InvalidInput, "Choose SELF or GIFT.");

        var recipientName = request.RecipientName?.Trim();
        var recipientPhone = request.RecipientPhone?.Trim();
        if (buyType == OrderBuyType.Self)
        {
            if (recipientName is not null || recipientPhone is not null)
                return ServiceResult<OrderResponse>.Fail(ServiceError.InvalidInput, "Leave recipient details empty for a self purchase.");
            recipientName = buyer.Name;
            recipientPhone = buyer.Phone;
        }
        else if (string.IsNullOrEmpty(recipientName) || string.IsNullOrEmpty(recipientPhone) || recipientPhone == buyer.Phone)
        {
            return ServiceResult<OrderResponse>.Fail(ServiceError.InvalidInput, "A gift requires a name and a phone number different from the buyer's.");
        }

        var giftId = request.EgiftPublicId.Trim();
        var method = request.PaymentMethodCode.Trim();
        var prior = await FindCheckout(buyer.Id, request.IdempotencyKey, ct);
        if (prior is not null)
            return ReplayCheckout(prior, request.Quantity, giftId, method, buyType, recipientName, recipientPhone);

        var gift = await db.Egifts.AsNoTracking().SingleOrDefaultAsync(x => x.PublicId == giftId, ct);
        if (gift is null || gift.Status != EgiftStatus.Active || gift.ExpiryDate < DateOnly.FromDateTime(DateTime.UtcNow))
            return ServiceResult<OrderResponse>.Fail(ServiceError.NotFound, "Active eGift not found.");
        if (request.Quantity > gift.Quantity - gift.Sold)
            return ServiceResult<OrderResponse>.Fail(ServiceError.Conflict, "The requested quantity exceeds available eGift stock.");

        var payment = await db.PaymentMethods.AsNoTracking().SingleOrDefaultAsync(x => x.Code == method && x.IsActive, ct);
        if (payment is null) return ServiceResult<OrderResponse>.Fail(ServiceError.NotFound, "Payment method not found.");
        var quote = EgiftPricing.Calculate(gift, payment, request.Quantity);
        if (!quote.Succeeded)
            return ServiceResult<OrderResponse>.Fail(quote.Failure.Error, quote.Failure.Message);

        var order = new Order
        {
            PublicId = Guid.NewGuid().ToString(),
            UserId = buyer.Id,
            EgiftId = gift.Id,
            PaymentMethodId = payment.Id,
            BuyType = buyType,
            Quantity = request.Quantity,
            FaceValue = gift.Amount,
            ExpiryDate = gift.ExpiryDate,
            UnitPrice = quote.Value.UnitPrice,
            DiscountAmount = quote.Value.DiscountAmount,
            TotalAmount = quote.Value.TotalAmount,
            BuyerName = buyer.Name,
            BuyerPhone = buyer.Phone,
            RecipientName = recipientName,
            RecipientPhone = recipientPhone,
            IdempotencyKey = request.IdempotencyKey,
            CreatedAt = CurrentUtcTimestamp()
        };
        db.Orders.Add(order);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
        {
            var existing = await FindCheckout(buyer.Id, request.IdempotencyKey, ct);
            if (existing is null) throw;
            return ReplayCheckout(existing, request.Quantity, giftId, method, buyType, recipientName, recipientPhone);
        }

        return ServiceResult<OrderResponse>.Success(ToResponse(new OrderDetails(order, gift.PublicId, payment.Code)));
    }

    public async Task<ServiceResult<OrderResponse>> Pay(string publicId, string? subject, CancellationToken ct)
    {
        var buyerId = await GetBuyerId(subject, ct);
        if (buyerId is null) return ServiceResult<OrderResponse>.Fail(ServiceError.Unauthenticated);

        var ownedOrder = db.Orders.AsNoTracking().Where(x => x.PublicId == publicId && x.UserId == buyerId.Value);
        var details = await WithDetails(ownedOrder).SingleOrDefaultAsync(ct);
        if (details is null) return ServiceResult<OrderResponse>.Fail(ServiceError.NotFound, "Order not found.");
        var order = details.Order;
        if (order.Status == OrderStatus.Paid) return ServiceResult<OrderResponse>.Success(ToResponse(details));
        if (order.Quantity is < 1 or > 1000)
            return ServiceResult<OrderResponse>.Fail(ServiceError.Conflict, "Order quantity is outside the supported ticket range.");
        if (order.Status == OrderStatus.Pending && order.CreatedAt < DateTime.UtcNow.AddMinutes(-30))
            return ServiceResult<OrderResponse>.Fail(ServiceError.Conflict, "This checkout is older than 30 minutes. Check out again with a new idempotency key.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var now = CurrentUtcTimestamp();
        var today = DateOnly.FromDateTime(now);
        if (order.ExpiryDate < today)
            return ServiceResult<OrderResponse>.Fail(ServiceError.Conflict, "The order has expired.");

        var stockUpdated = await db.Egifts
            .Where(x => x.Id == order.EgiftId && x.Status == EgiftStatus.Active && x.ExpiryDate >= today
                && x.Quantity - x.Sold >= order.Quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Sold, x => x.Sold + order.Quantity)
                .SetProperty(x => x.UpdatedAt, now), ct);

        // A concurrent payment can finish while this request waits on the stock row.
        var current = await ownedOrder.SingleAsync(ct);
        if (current.Status == OrderStatus.Paid)
            return ServiceResult<OrderResponse>.Success(ToResponse(details with { Order = current }));
        if (stockUpdated == 0)
            return ServiceResult<OrderResponse>.Fail(ServiceError.Conflict, "The eGift is unavailable or has insufficient stock.");

        var gift = await db.Egifts.AsNoTracking().SingleAsync(x => x.Id == order.EgiftId, ct);
        var limitMessage = await CheckPurchaseLimits(order, gift, ct);
        if (limitMessage is not null)
            return ServiceResult<OrderResponse>.Fail(ServiceError.Conflict, limitMessage);

        var paid = await ownedOrder.Where(x => x.Status == OrderStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, OrderStatus.Paid)
                .SetProperty(x => x.PaidAt, now), ct);
        if (paid == 0) return ServiceResult<OrderResponse>.Fail(ServiceError.Conflict, "Order status changed. Retry payment.");

        foreach (var code in PromoCodeGenerator.GenerateUnique(order.Quantity))
        {
            db.Tickets.Add(new Ticket
            {
                EgiftId = order.EgiftId,
                OrderId = order.Id,
                OwnerPhone = order.RecipientPhone,
                CardNo = Convert.ToHexString(RandomNumberGenerator.GetBytes(8)),
                PromoLookup = protector.Lookup(code),
                PromoEnc = protector.Encrypt(code),
                FaceValue = order.FaceValue,
                ExpiryDate = order.ExpiryDate,
                Status = TicketStatus.Active,
                CreatedAt = now
            });
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
        {
            return ServiceResult<OrderResponse>.Fail(ServiceError.Conflict, "Ticket issuance could not complete. Retry payment.");
        }

        await transaction.CommitAsync(ct);
        order.Status = OrderStatus.Paid;
        order.PaidAt = now;
        return ServiceResult<OrderResponse>.Success(ToResponse(details));
    }

    public async Task<ServiceResult<List<OrderResponse>>> History(string? subject, int skip, int take, CancellationToken ct)
    {
        if (skip < 0 || take is < 1 or > 100) return ServiceResult<List<OrderResponse>>.Fail(ServiceError.InvalidInput, "Skip must be non-negative and take must be between 1 and 100.");
        var buyerId = await GetBuyerId(subject, ct);
        if (buyerId is null) return ServiceResult<List<OrderResponse>>.Fail(ServiceError.Unauthenticated);

        var orders = db.Orders.AsNoTracking()
            .Where(x => x.UserId == buyerId.Value && x.Status == OrderStatus.Paid)
            .OrderByDescending(x => x.PaidAt).ThenByDescending(x => x.Id).Skip(skip).Take(take);
        var details = await WithDetails(orders).ToListAsync(ct);
        return ServiceResult<List<OrderResponse>>.Success(details
            .OrderByDescending(x => x.Order.PaidAt).ThenByDescending(x => x.Order.Id)
            .Select(ToResponse).ToList());
    }

    private async Task<string?> CheckPurchaseLimits(Order order, Egift gift, CancellationToken ct)
    {
        var paidOrders = db.Orders.Where(x => x.EgiftId == order.EgiftId && x.Status == OrderStatus.Paid);
        var purchased = await paidOrders.Where(x => x.UserId == order.UserId && x.BuyType == order.BuyType)
            .SumAsync(x => (long)x.Quantity, ct);
        var buyerLimit = order.BuyType == OrderBuyType.Self ? gift.SelfMaxBuyLimit : gift.GiftMaxBuyLimit;
        if (purchased + order.Quantity > buyerLimit) return "Buyer purchase limit exceeded.";
        if (order.BuyType == OrderBuyType.Self) return null;

        var received = await paidOrders.Where(x => x.BuyType == OrderBuyType.Gift && x.RecipientPhone == order.RecipientPhone)
            .SumAsync(x => (long)x.Quantity, ct);
        return received + order.Quantity > gift.GiftPerRecipientLimit ? "Recipient gift limit exceeded." : null;
    }

    private Task<long?> GetBuyerId(string? subject, CancellationToken ct) =>
        db.Users.AsNoTracking().Where(x => x.PublicId == subject).Select(x => (long?)x.Id).SingleOrDefaultAsync(ct);

    private Task<OrderDetails?> FindCheckout(long userId, string key, CancellationToken ct) =>
        WithDetails(db.Orders.AsNoTracking().Where(x => x.UserId == userId && x.IdempotencyKey == key)).SingleOrDefaultAsync(ct);

    private IQueryable<OrderDetails> WithDetails(IQueryable<Order> orders) =>
        from order in orders
        join gift in db.Egifts on order.EgiftId equals gift.Id
        join payment in db.PaymentMethods on order.PaymentMethodId equals payment.Id
        select new OrderDetails(order, gift.PublicId, payment.Code);

    private static ServiceResult<OrderResponse> ReplayCheckout(
        OrderDetails prior, int quantity, string giftId, string method, OrderBuyType buyType, string name, string phone)
    {
        var order = prior.Order;
        if (order.Quantity != quantity || prior.EgiftPublicId != giftId || order.BuyType != buyType
            || !string.Equals(prior.PaymentMethodCode, method, StringComparison.OrdinalIgnoreCase)
            || (buyType == OrderBuyType.Gift && (order.RecipientName != name || order.RecipientPhone != phone)))
            return ServiceResult<OrderResponse>.Fail(ServiceError.Conflict, "This idempotency key was already used for a different checkout. Use a new key for a new order.");

        return ServiceResult<OrderResponse>.Success(ToResponse(prior));
    }

    private static OrderResponse ToResponse(OrderDetails details)
    {
        var order = details.Order;
        return new(order.PublicId, details.EgiftPublicId, details.PaymentMethodCode, EnumText.Format(order.BuyType),
            order.Quantity, order.UnitPrice, order.DiscountAmount, order.TotalAmount,
            MaskPhone(order.RecipientPhone), EnumText.Format(order.Status),
            DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Utc),
            order.PaidAt is { } paidAt ? DateTime.SpecifyKind(paidAt, DateTimeKind.Utc) : null);
    }

    private static string MaskPhone(string phone) =>
        phone.Length <= 4 ? new string('*', phone.Length) : new string('*', phone.Length - 4) + phone[^4..];

    private static DateTime CurrentUtcTimestamp()
    {
        // MySQL DATETIME(6) stores microseconds. Match that precision on the first response.
        var now = DateTime.UtcNow;
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }

    private sealed record OrderDetails(Order Order, string EgiftPublicId, string PaymentMethodCode);
}
