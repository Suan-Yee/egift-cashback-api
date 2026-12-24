using EGift.Api.Contracts;

namespace EGift.Api.Services.Interfaces;

public interface IAuthService
{
    Task<ServiceResult<RegisterResponse>> Register(RegisterRequest request);
    Task<ServiceResult<AuthTokens>> Login(LoginRequest request);
    Task<ServiceResult<AuthTokens>> Refresh(string refreshToken);
    Task Logout(string? refreshToken);
}
