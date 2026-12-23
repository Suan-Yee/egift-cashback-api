using EGift.Api.Models.Enums;

namespace EGift.Api.Models;

public sealed class TicketBatch
{
    public long Id { get; set; }
    public string PublicId { get; set; } = Guid.NewGuid().ToString();
    public long EgiftId { get; set; }
    public string RecipientsJson { get; set; } = string.Empty;
    public decimal FaceValue { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public byte[] RequestHash { get; set; } = Array.Empty<byte>();
    public int Total { get; set; }
    public TicketBatchStatus Status { get; set; } = TicketBatchStatus.Queued;
    public int Attempts { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public long CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
