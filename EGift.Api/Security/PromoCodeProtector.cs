using System.Security.Cryptography;
using System.Text;

namespace EGift.Api.Security;

public sealed class PromoCodeProtector
{
    private readonly byte[] lookupKey;
    private readonly byte[] encryptionKey;

    public PromoCodeProtector(byte[] lookupKey, byte[] encryptionKey)
    {
        ArgumentNullException.ThrowIfNull(lookupKey);
        ArgumentNullException.ThrowIfNull(encryptionKey);
        if (lookupKey.Length != 32 || encryptionKey.Length != 32) throw new ArgumentException("Keys must be 32 bytes.");
        if (CryptographicOperations.FixedTimeEquals(lookupKey, encryptionKey)) throw new ArgumentException("Keys must be distinct.");
        this.lookupKey = lookupKey.ToArray();
        this.encryptionKey = encryptionKey.ToArray();
    }

    private static void ValidateCode(string code)
    {
        if (code is null || code.Length != 11 ||
        !code.Take(6).All(char.IsAsciiDigit) ||
        !code.Skip(6).All(c => c is >= 'A' and <= 'Z'))
            throw new ArgumentException("Invalid promo code.", nameof(code));
    }

    public byte[] Lookup(string code)
    {
        ValidateCode(code);
        return HMACSHA256.HashData(lookupKey, Encoding.ASCII.GetBytes(code));
    }

    public byte[] Encrypt(string code)
    {
        ValidateCode(code);
        var result = new byte[40];
        result[0] = 1;
        RandomNumberGenerator.Fill(result.AsSpan(1, 12));
        using var aes = new AesGcm(encryptionKey, 16);
        aes.Encrypt(result.AsSpan(1, 12), Encoding.ASCII.GetBytes(code),
        result.AsSpan(13, 11), result.AsSpan(24, 16), result.AsSpan(0, 1));
        return result;

    }

    public string Decrypt(byte[] payload)
    {
        if (payload is null || payload.Length != 40 || payload[0] != 1) throw new ArgumentException("Invalid protected code.");
        var plaintext = new byte[11];
        using var aes = new AesGcm(encryptionKey, 16);
        aes.Decrypt(payload.AsSpan(1, 12), payload.AsSpan(13, 11), payload.AsSpan(24, 16), plaintext, payload.AsSpan(0, 1));
        var code = Encoding.ASCII.GetString(plaintext);
        ValidateCode(code);
        return code;

    }
}