using EGift.Api.Models;
using EGift.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EGift.Api.Data.Configurations;

public sealed class EgiftConfiguration : IEntityTypeConfiguration<Egift>
{
    public void Configure(EntityTypeBuilder<Egift> gift)
    {
        gift.ToTable("egifts");
        gift.HasKey(x => x.Id);
        gift.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        gift.Property(x => x.PublicId).HasColumnName("public_id").HasMaxLength(36).IsRequired();
        gift.HasIndex(x => x.PublicId).IsUnique();
        gift.Property(x => x.CardNo).HasColumnName("card_no").HasColumnType("char(16)").IsRequired();
        gift.HasIndex(x => x.CardNo).IsUnique().HasDatabaseName("uq_egifts_card_no");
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
        gift.Property(x => x.Status).HasColumnName("status").HasConversion<UpperSnakeCaseEnumConverter<EgiftStatus>>().HasMaxLength(10).IsRequired();
        gift.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
        gift.Property(x => x.CreatedBy).HasColumnName("created_by");
        gift.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        gift.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");
        gift.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(6)");
    }
}

