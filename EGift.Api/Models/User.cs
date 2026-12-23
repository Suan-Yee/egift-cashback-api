using EGift.Api.Models.Enums;

namespace EGift.Api.Models;

public sealed class User
{
    public long Id { get; set; }
    public string PublicId { get; set; } = Guid.NewGuid().ToString();
    public string Phone { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Customer;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
