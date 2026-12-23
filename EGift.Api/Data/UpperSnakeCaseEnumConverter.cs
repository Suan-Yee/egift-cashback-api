using EGift.Api.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EGift.Api.Data;

internal sealed class UpperSnakeCaseEnumConverter<TEnum>() : ValueConverter<TEnum, string>(
    value => EnumText.Format(value),
    text => EnumText.Parse<TEnum>(text))
    where TEnum : struct, Enum;
