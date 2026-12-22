using System.Diagnostics.CodeAnalysis;

namespace EGift.Api.Services;

public enum ServiceError
{
    InvalidInput,
    Unauthenticated,
    Forbidden,
    NotFound,
    Conflict,
    InvalidConfiguration
}

public sealed record ServiceFailure(ServiceError Error, string? Message);

public sealed class ServiceResult<T> where T : class
{
    private ServiceResult(T? value, ServiceFailure? failure)
    {
        Value = value;
        Failure = failure;
    }

    public T? Value { get; }
    public ServiceFailure? Failure { get; }

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Failure))]
    public bool Succeeded => Value is not null;

    public static ServiceResult<T> Success(T value) => new(value, null);

    public static ServiceResult<T> Fail(ServiceError error, string? message = null) =>
        new(null, new ServiceFailure(error, message));
}
