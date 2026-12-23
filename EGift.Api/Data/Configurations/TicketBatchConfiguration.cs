using EGift.Api.Models;
using EGift.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EGift.Api.Data.Configurations;

public sealed class TicketBatchConfiguration : IEntityTypeConfiguration<TicketBatch>
{
    public void Configure(EntityTypeBuilder<TicketBatch> ticketBatch)
    {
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
        ticketBatch.Property(x => x.Status).HasColumnName("status").HasConversion<UpperSnakeCaseEnumConverter<TicketBatchStatus>>().HasMaxLength(10);
        ticketBatch.Property(x => x.Attempts).HasColumnName("attempts");
        ticketBatch.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(64);
        ticketBatch.Property(x => x.CreatedBy).HasColumnName("created_by");
        ticketBatch.Property(x => x.CreatedAt).HasColumnName("created_at");
        ticketBatch.Property(x => x.CompletedAt).HasColumnName("completed_at");
    }
}

