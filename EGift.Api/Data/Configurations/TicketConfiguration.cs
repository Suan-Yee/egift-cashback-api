using EGift.Api.Models;
using EGift.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EGift.Api.Data.Configurations;

public sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> ticket)
    {
        ticket.ToTable("tickets");
        ticket.HasKey(x => x.Id);
        ticket.Property(x => x.Id).HasColumnName("id");
        ticket.Property(x => x.PublicId).HasColumnName("public_id").HasMaxLength(36);
        ticket.Property(x => x.EgiftId).HasColumnName("egift_id");
        ticket.Property(x => x.OrderId).HasColumnName("order_id");
        ticket.Property(x => x.BatchId).HasColumnName("batch_id");
        ticket.Property(x => x.OwnerPhone).HasColumnName("owner_phone").HasMaxLength(16);
        ticket.Property(x => x.CardNo).HasColumnName("card_no").HasMaxLength(16);
        ticket.Property(x => x.PromoLookup).HasColumnName("promo_lookup").HasColumnType("binary(32)");
        ticket.Property(x => x.PromoEnc).HasColumnName("promo_enc").HasColumnType("varbinary(64)");
        ticket.Property(x => x.FaceValue).HasColumnName("face_value").HasColumnType("decimal(19,2)");
        ticket.Property(x => x.ExpiryDate).HasColumnName("expiry_date");
        ticket.Property(x => x.Status).HasColumnName("status").HasConversion<UpperSnakeCaseEnumConverter<TicketStatus>>().HasMaxLength(10);
        ticket.Property(x => x.UsedAt).HasColumnName("used_at");
        ticket.Property(x => x.RedeemedBy).HasColumnName("redeemed_by");
        ticket.HasOne<User>().WithMany().HasForeignKey(x => x.RedeemedBy).OnDelete(DeleteBehavior.Restrict);
        ticket.Property(x => x.CreatedAt).HasColumnName("created_at");
    }
}

