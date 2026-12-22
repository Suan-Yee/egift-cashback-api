namespace EGift.Api.Models;

public class Redemption
{
    public long Id { get; set; }
    public long TicketId { get; set; }
    public long MerchantId { get; set; }
    public long RedeemedBy { get; set; }
    public string MerchantRef { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
