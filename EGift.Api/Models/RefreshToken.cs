namespace EGift.Api.Models;

public sealed class RefreshToken
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string FamilyId { get; set; } = Guid.NewGuid().ToString();
    public DateTime FamilyStartedAt { get; set; } = DateTime.UtcNow;
    public byte[] TokenHash { get; set; } = Array.Empty<byte>();
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public long? ReplacedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}