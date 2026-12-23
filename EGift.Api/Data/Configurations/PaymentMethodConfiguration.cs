using EGift.Api.Models;
using EGift.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EGift.Api.Data.Configurations;

public sealed class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> paymentMethod)
    {
        paymentMethod.ToTable("payment_methods");
        paymentMethod.HasKey(x => x.Id);
        paymentMethod.Property(x => x.Id).HasColumnName("id");
        paymentMethod.Property(x => x.Code).HasColumnName("code").HasMaxLength(20);
        paymentMethod.Property(x => x.Name).HasColumnName("name").HasMaxLength(50);
        paymentMethod.Property(x => x.FixedDiscountPercent).HasColumnName("fixed_discount_percent").HasColumnType("decimal(5,2)");
        paymentMethod.Property(x => x.IsActive).HasColumnName("is_active");
    }
}

