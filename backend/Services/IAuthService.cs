using Backend.Auth;

namespace Backend.Services;

/// <summary>
/// Сервис аутентификации пользователей и выдачи JWT-токенов.
/// </summary>
public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(
        string login,
        string password,
        string? remoteIp = null,
        CancellationToken ct = default);
}
