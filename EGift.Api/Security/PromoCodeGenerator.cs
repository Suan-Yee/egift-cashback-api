using System.Security.Cryptography;

namespace EGift.Api.Security;

public static class PromoCodeGenerator
{
    public static string Generate()
    {
        Span<char> chars = stackalloc char[11];
        for (var i = 0; i < 6; i++) chars[i] = (char)('0' + RandomNumberGenerator.GetInt32(10));
        for (var i = 6; i < 11; i++) chars[i] = (char)('A' + RandomNumberGenerator.GetInt32(26));
        return new string(chars);
    }
    public static IReadOnlyList<string> GenerateUnique(int count)
    {
        if (count < 1 || count > 1000) throw new ArgumentOutOfRangeException(nameof(count));
        var codes = new HashSet<string>(StringComparer.Ordinal);
        while (codes.Count < count) codes.Add(Generate());
        return codes.ToArray();
    }
}