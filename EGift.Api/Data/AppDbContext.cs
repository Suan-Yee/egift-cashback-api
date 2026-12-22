using EGift.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EGift.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Egift> Egifts => Set<Egift>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketBatch> TicketBatches => Set<TicketBatch>();
    public DbSet<Redemption> Redemptions => Set<Redemption>();
    public DbSet<Merchant> Merchants => Set<Merchant>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<PurchaseCounter> PurchaseCounters => Set<PurchaseCounter>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateOnly>()
            .HaveConversion<MySqlDateConverter>()
            .HaveColumnType("date");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<User>();
        user.ToTable("users");
        user.HasKey(x => x.Id);
        user.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        user.Property(x => x.PublicId).HasColumnName("public_id").HasMaxLength(36).IsRequired();
        user.HasIndex(x => x.PublicId).IsUnique();
        user.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(15).IsRequired();
        user.HasIndex(x => x.Phone).IsUnique();
        user.Property(x => x.PhoneVerifiedAt).HasColumnName("phone_verified_at").HasColumnType("datetime(6)");
        user.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
        user.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
        user.Property(x => x.Role).HasColumnName("role").HasMaxLength(20).IsRequired();
        user.Property(x => x.MerchantId).HasColumnName("merchant_id");
        user.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");
        user.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(6)");

        var token = modelBuilder.Entity<RefreshToken>();
        token.ToTable("refresh_tokens");
        token.HasKey(x => x.Id);
        token.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        token.Property(x => x.UserId).HasColumnName("user_id");
        token.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        token.Property(x => x.FamilyId).HasColumnName("family_id").HasMaxLength(36).IsRequired();
        token.Property(x => x.FamilyStartedAt).HasColumnName("family_started_at").HasColumnType("datetime(6)");
        token.Property(x => x.TokenHash).HasColumnName("token_hash").HasColumnType("binary(32)").IsRequired();
        token.HasIndex(x => x.TokenHash).IsUnique();
        token.Property(x => x.ExpiresAt).HasColumnName("expires_at").HasColumnType("datetime(6)");
        token.Property(x => x.RevokedAt).HasColumnName("revoked_at").HasColumnType("datetime(6)");
        token.Property(x => x.ReplacedById).HasColumnName("replaced_by_id");
        token.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");

        var gift = modelBuilder.Entity<Egift>();
        gift.ToTable("egifts");
        gift.HasKey(x => x.Id);
        gift.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        gift.Property(x => x.PublicId).HasColumnName("public_id").HasMaxLength(36).IsRequired();
        gift.HasIndex(x => x.PublicId).IsUnique();
        gift.Property(x => x.Title).HasColumnName("title").HasMaxLength(150).IsRequired();
        gift.Property(x => x.Description).HasColumnName("description").HasColumnType("text");
        gift.Property(x => x.Amount).HasColumnName("amount").HasPrecision(19, 2);
        gift.Property(x => x.SellingPrice).HasColumnName("selling_price").HasPrecision(19, 2);
        gift.Property(x => x.OtherDiscountPercent).HasColumnName("other_discount_percent").HasPrecision(5, 2);
        gift.Property(x => x.Quantity).HasColumnName("quantity");
        gift.Property(x => x.Sold).HasColumnName("sold");
        gift.Property(x => x.ExpiryDate).HasColumnName("expiry_date").HasColumnType("date");
        gift.Property(x => x.SelfMaxBuyLimit).HasColumnName("self_max_buy_limit");
        gift.Property(x => x.GiftMaxBuyLimit).HasColumnName("gift_max_buy_limit");
        gift.Property(x => x.GiftPerRecipientLimit).HasColumnName("gift_per_recipient_limit");
        gift.Property(x => x.Status).HasColumnName("status").HasMaxLength(10).IsRequired();
        gift.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
        gift.Property(x => x.CreatedBy).HasColumnName("created_by");
        gift.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        gift.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");
        gift.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(6)");

        var merchant = modelBuilder.Entity<Merchant>();
        merchant.ToTable("merchants");
        merchant.HasKey(x => x.Id);
        merchant.Property(x => x.Id).HasColumnName("id");
        merchant.Property(x => x.PublicId).HasColumnName("public_id").HasMaxLength(36).IsRequired();
        merchant.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
        merchant.Property(x => x.IsActive).HasColumnName("is_active");
        merchant.Property(x => x.CreatedAt).HasColumnName("created_at");

        var order = modelBuilder.Entity<Order>();
        order.ToTable("orders");
        order.HasKey(x => x.Id);
        order.Property(x => x.Id).HasColumnName("id");
        order.Property(x => x.PublicId).HasColumnName("public_id").HasMaxLength(36);
        order.Property(x => x.UserId).HasColumnName("user_id");
        order.Property(x => x.EgiftId).HasColumnName("egift_id");
        order.Property(x => x.BuyType).HasColumnName("buy_type").HasMaxLength(10);
        order.Property(x => x.Quantity).HasColumnName("quantity");
        order.Property(x => x.FaceValue).HasColumnName("face_value").HasColumnType("decimal(19,2)");
        order.Property(x => x.ExpiryDate).HasColumnName("expiry_date").HasColumnType("date");
        order.Property(x => x.UnitPrice).HasColumnName("unit_price").HasColumnType("decimal(19,2)");
        order.Property(x => x.OtherDiscountPercent).HasColumnName("other_discount_percent").HasColumnType("decimal(5,2)");
        order.Property(x => x.DiscountAmount).HasColumnName("discount_amount").HasColumnType("decimal(19,2)");
        order.Property(x => x.TotalAmount).HasColumnName("total_amount").HasColumnType("decimal(19,2)");
        order.Property(x => x.BuyerName).HasColumnName("buyer_name").HasMaxLength(100);
        order.Property(x => x.BuyerPhone).HasColumnName("buyer_phone").HasMaxLength(15);
        order.Property(x => x.RecipientName).HasColumnName("recipient_name").HasMaxLength(100);
        order.Property(x => x.RecipientPhone).HasColumnName("recipient_phone").HasMaxLength(15);
        order.Property(x => x.Status).HasColumnName("status").HasMaxLength(10);
        order.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(64);
        order.Property(x => x.RequestHash).HasColumnName("request_hash").HasColumnType("binary(32)");
        order.Property(x => x.ReservedUntil).HasColumnName("reserved_until").HasColumnType("datetime(6)");
        order.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");
        order.Property(x => x.PaidAt).HasColumnName("paid_at").HasColumnType("datetime(6)");

        var paymentMethod = modelBuilder.Entity<PaymentMethod>();
        paymentMethod.ToTable("payment_methods");
        paymentMethod.HasKey(x => x.Id);
        paymentMethod.Property(x => x.Id).HasColumnName("id");
        paymentMethod.Property(x => x.Code).HasColumnName("code").HasMaxLength(20);
        paymentMethod.Property(x => x.Name).HasColumnName("name").HasMaxLength(50);
        paymentMethod.Property(x => x.FixedDiscountPercent).HasColumnName("fixed_discount_percent").HasColumnType("decimal(5,2)");
        paymentMethod.Property(x => x.IsActive).HasColumnName("is_active");

        var purchaseCounter = modelBuilder.Entity<PurchaseCounter>();
        purchaseCounter.ToTable("purchase_counters");
        purchaseCounter.HasKey(x => new { x.EgiftId, x.Phone, x.Role });
        purchaseCounter.Property(x => x.EgiftId).HasColumnName("egift_id");
        purchaseCounter.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(15);
        purchaseCounter.Property(x => x.Role).HasColumnName("role").HasMaxLength(12);
        purchaseCounter.Property(x => x.Count).HasColumnName("count");
        purchaseCounter.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(6)");

        var redemption = modelBuilder.Entity<Redemption>();
        redemption.ToTable("redemptions");
        redemption.HasKey(x => x.Id);
        redemption.Property(x => x.Id).HasColumnName("id");
        redemption.Property(x => x.TicketId).HasColumnName("ticket_id");
        redemption.Property(x => x.MerchantId).HasColumnName("merchant_id");
        redemption.Property(x => x.RedeemedBy).HasColumnName("redeemed_by");
        redemption.Property(x => x.MerchantRef).HasColumnName("merchant_ref").HasMaxLength(64).IsRequired();
        redemption.Property(x => x.CreatedAt).HasColumnName("created_at");

        var ticket = modelBuilder.Entity<Ticket>();
        ticket.ToTable("tickets");
        ticket.HasKey(x => x.Id);
        ticket.Property(x => x.Id).HasColumnName("id");
        ticket.Property(x => x.PublicId).HasColumnName("public_id").HasMaxLength(36);
        ticket.Property(x => x.EgiftId).HasColumnName("egift_id");
        ticket.Property(x => x.OrderId).HasColumnName("order_id");
        ticket.Property(x => x.BatchId).HasColumnName("batch_id");
        ticket.Property(x => x.OwnerPhone).HasColumnName("owner_phone").HasMaxLength(15);
        ticket.Property(x => x.CardNo).HasColumnName("card_no").HasMaxLength(16);
        ticket.Property(x => x.PromoLookup).HasColumnName("promo_lookup").HasColumnType("binary(32)");
        ticket.Property(x => x.PromoEnc).HasColumnName("promo_enc").HasColumnType("varbinary(64)");
        ticket.Property(x => x.FaceValue).HasColumnName("face_value").HasColumnType("decimal(19,2)");
        ticket.Property(x => x.ExpiryDate).HasColumnName("expiry_date");
        ticket.Property(x => x.Status).HasColumnName("status").HasMaxLength(10);
        ticket.Property(x => x.UsedAt).HasColumnName("used_at");
        ticket.Property(x => x.CreatedAt).HasColumnName("created_at");

        var ticketBatch = modelBuilder.Entity<TicketBatch>();
        ticketBatch.ToTable("ticket_batches");
        ticketBatch.HasKey(x => x.Id);
        ticketBatch.Property(x => x.Id).HasColumnName("id");
        ticketBatch.Property(x => x.PublicId).HasColumnName("public_id").HasMaxLength(36);
        ticketBatch.Property(x => x.EgiftId).HasColumnName("egift_id");
        ticketBatch.Property(x => x.RecipientsJson).HasColumnName("recipients_json").HasColumnType("json");
        ticketBatch.Property(x => x.FaceValue).HasColumnName("face_value").HasColumnType("decimal(19,2)");
        ticketBatch.Property(x => x.ExpiryDate).HasColumnName("expiry_date");
        ticketBatch.Property(x => x.RequestHash).HasColumnName("request_hash").HasColumnType("binary(32)");
        ticketBatch.Property(x => x.Total).HasColumnName("total");
        ticketBatch.Property(x => x.Status).HasColumnName("status").HasMaxLength(10);
        ticketBatch.Property(x => x.Attempts).HasColumnName("attempts");
        ticketBatch.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(64);
        ticketBatch.Property(x => x.CreatedBy).HasColumnName("created_by");
        ticketBatch.Property(x => x.CreatedAt).HasColumnName("created_at");
        ticketBatch.Property(x => x.CompletedAt).HasColumnName("completed_at");
    }

    private sealed class MySqlDateConverter() : ValueConverter<DateOnly, DateTime>(
        date => date.ToDateTime(TimeOnly.MinValue),
        value => DateOnly.FromDateTime(value));
}
