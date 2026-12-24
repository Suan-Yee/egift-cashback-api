using System.Security.Cryptography;
using EGift.Api.Models;
using EGift.Api.Security;

namespace EGift.Api.Services;

public sealed class TicketIssuer(PromoCodeProtector protector)
{
    private const int CardNumberBytes = 8;

    public Ticket Create(long egiftId, string phone, decimal faceValue, DateOnly expiryDate,
        DateTime issuedAt, string promoCode) => new()
    {
        EgiftId = egiftId,
        OwnerPhone = phone,
        CardNo = Convert.ToHexString(RandomNumberGenerator.GetBytes(CardNumberBytes)),
        PromoLookup = protector.Lookup(promoCode),
        PromoEnc = protector.Encrypt(promoCode),
        FaceValue = faceValue,
        ExpiryDate = expiryDate,
        CreatedAt = issuedAt
    };
}
