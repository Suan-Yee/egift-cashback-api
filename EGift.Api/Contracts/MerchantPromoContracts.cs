using System.ComponentModel.DataAnnotations;

namespace EGift.Api.Contracts;

public sealed record PromoCodeRequest([Required] string PromoCode);

public sealed record MerchantTicketResponse(
    string PublicId, string CardNo, decimal FaceValue, DateOnly ExpiryDate, string Status, DateTime? UsedAt);
