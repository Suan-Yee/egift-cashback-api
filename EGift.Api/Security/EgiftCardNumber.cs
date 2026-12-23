using System.Security.Cryptography;

namespace EGift.Api.Security;

internal static class EgiftCardNumber
{
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    public static string Generate()
    {
        Span<byte> random = stackalloc byte[15];
        RandomNumberGenerator.Fill(random);
        Span<char> number = stackalloc char[16];
        int sum = 0;
        int factor = 2;

        for (int i = random.Length - 1; i >= 0; i--)
        {
            int digit = random[i] % Alphabet.Length;
            number[i] = Alphabet[digit];
            int product = digit * factor;
            sum += product / Alphabet.Length + product % Alphabet.Length;
            factor = 3 - factor;
        }

        number[^1] = Alphabet[(Alphabet.Length - sum % Alphabet.Length) % Alphabet.Length];
        return new string(number);
    }

    public static string Format(string number) =>
        $"GC-{number[..4]}-{number[4..8]}-{number[8..12]}-{number[12..]}";
}
