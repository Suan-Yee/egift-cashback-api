namespace EGift.Api.Models;

public sealed class PaymentMethod
{
    public short Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal? FixedDiscountPercent { get; set; }
    public bool IsActive { get; set; }
}
    
