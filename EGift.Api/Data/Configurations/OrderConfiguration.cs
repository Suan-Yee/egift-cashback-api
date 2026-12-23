using EGift.Api.Models;
using EGift.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EGift.Api.Data.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> order)
    {
        order.ToTable("orders");
        order.HasKey(x => x.Id);
        order.Property(x => x.Id).HasColumnName("id");
        order.Property(x => x.PublicId).HasColumnName("public_id").HasMaxLength(36);
        order.Property(x => x.UserId).HasColumnName("user_id");
        order.Property(x => x.EgiftId).HasColumnName("egift_id");
        order.Property(x => x.PaymentMethodId).HasColumnName("payment_method_id");
        order.HasOne<PaymentMethod>().WithMany().HasForeignKey(x => x.PaymentMethodId).OnDelete(DeleteBehavior.Restrict);
        order.Property(x => x.BuyType).HasColumnName("buy_type").HasConversion<UpperSnakeCaseEnumConverter<OrderBuyType>>().HasMaxLength(10);
        order.Property(x => x.Quantity).HasColumnName("quantity");
        order.Property(x => x.FaceValue).HasColumnName("face_value").HasColumnType("decimal(19,2)");
        order.Property(x => x.ExpiryDate).HasColumnName("expiry_date").HasColumnType("date");
        order.Property(x => x.UnitPrice).HasColumnName("unit_price").HasColumnType("decimal(19,2)");
        order.Property(x => x.DiscountAmount).HasColumnName("discount_amount").HasColumnType("decimal(19,2)");
        order.Property(x => x.TotalAmount).HasColumnName("total_amount").HasColumnType("decimal(19,2)");
        order.Property(x => x.BuyerName).HasColumnName("buyer_name").HasMaxLength(100);
        order.Property(x => x.BuyerPhone).HasColumnName("buyer_phone").HasMaxLength(16);
        order.Property(x => x.RecipientName).HasColumnName("recipient_name").HasMaxLength(100);
        order.Property(x => x.RecipientPhone).HasColumnName("recipient_phone").HasMaxLength(16);
        order.Property(x => x.Status).HasColumnName("status").HasConversion<UpperSnakeCaseEnumConverter<OrderStatus>>().HasMaxLength(10);
        order.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(64);
        order.HasIndex(x => new { x.UserId, x.IdempotencyKey }).IsUnique().HasDatabaseName("uq_orders_user_idem");
        order.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");
        order.Property(x => x.PaidAt).HasColumnName("paid_at").HasColumnType("datetime(6)");
    }
}

