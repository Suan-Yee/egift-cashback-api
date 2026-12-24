namespace EGift.Api.Data;

internal static class MoneyColumn
{
    // Maximum positive value of DECIMAL(19,2).
    internal const decimal Maximum = 99_999_999_999_999_999.99m;

    internal static bool HasValidScale(decimal amount) => decimal.Round(amount, 2) == amount;
}
