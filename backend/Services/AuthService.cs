using Backend.Auth;
using Backend.Data;
using Backend.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

/// <summary>
/// Реализация аутентификации с защитой от timing-атак перебора email и логированием неудачных попыток.
/// </summary>
public class AuthService : IAuthService
{
    private static readonly User DummyUser = new();
    private static readonly string DummyHash = new PasswordHasher<User>()
        .HashPassword(DummyUser, "dummy-password-for-timing-protection");

    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IJwtTokenService _tokenService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        AppDbContext db,
        IPasswordHasher<User> passwordHasher,
        IJwtTokenService tokenService,
        ILogger<AuthService> logger)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _logger = logger;
    }

    public async Task<LoginResponse?> LoginAsync(
        string login,
        string password,
        string? remoteIp = null,
        CancellationToken ct = default)
    {
        var normalizedLogin = login.Trim().ToLowerInvariant();

        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalizedLogin, ct);

        if (user is null || string.IsNullOrEmpty(user.PasswordHash))
        {
            _passwordHasher.VerifyHashedPassword(DummyUser, DummyHash, password);
            _logger.LogWarning("Login failed for {Login} from {Ip}", normalizedLogin, remoteIp ?? "unknown");
            return null;
        }

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (verification == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning("Login failed for {Login} from {Ip}", normalizedLogin, remoteIp ?? "unknown");
            return null;
        }

        return _tokenService.CreateToken(user);
    }
}
