using EGift.Api.Models.Enums;

namespace EGift.Api.Models;

public sealed class Ticket
{
    public long Id { get; set; }
    public string PublicId { get; set; } = Guid.NewGuid().ToString();
    public long EgiftId { get; set; }
    public long? OrderId { get; set; }
    public long? BatchId { get; set; }
    public string OwnerPhone { get; set; } = string.Empty;
    public string CardNo { get; set; } = string.Empty;
    public byte[] PromoLookup { get; set; } = Array.Empty<byte>();
    public byte[] PromoEnc { get; set; } = Array.Empty<byte>();
    public decimal FaceValue { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public TicketStatus Status { get; set; } = TicketStatus.Active;
    public DateTime? UsedAt { get; set; }
    public long? RedeemedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}
