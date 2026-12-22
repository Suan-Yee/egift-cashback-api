using QRCoder;

namespace EGift.Api.Security;

public static class TicketQr
{
    public static byte[] CreatePng(string promoCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(promoCode);
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(promoCode, QRCodeGenerator.ECCLevel.Q);
        var qr = new PngByteQRCode(data);
        return qr.GetGraphic(20);
    }
}