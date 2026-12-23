using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using PhoneNumbers;

namespace EGift.Api.Validation;

public static class InternationalPhone
{
    public static bool IsValid(string? value)
    {
        if (string.IsNullOrEmpty(value) || !Regex.IsMatch(value, @"\A\+[1-9][0-9]{1,14}\z"))
            return false;

        var numbers = PhoneNumberUtil.GetInstance();
        try
        {
            var parsed = numbers.Parse(value, null);
            return numbers.IsValidNumber(parsed) &&
                numbers.Format(parsed, PhoneNumberFormat.E164) == value;
        }
        catch (NumberParseException)
        {
            return false;
        }
    }
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class InternationalPhoneAttribute : ValidationAttribute
{
    public InternationalPhoneAttribute() : base("Enter a valid international phone number with its country code, such as +959123456789.") { }

    public override bool IsValid(object? value) => value is null || value is string phone && InternationalPhone.IsValid(phone);
}
