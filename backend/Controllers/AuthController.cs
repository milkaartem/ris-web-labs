using System.Security.Claims;
using Backend.Auth;
using Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Вход в систему по логину (email) и паролю с выдачей JWT Bearer.
    /// </summary>
    [EnableRateLimiting("login")]
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var remoteIp = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _authService.LoginAsync(
            request.Login,
            request.Password,
            remoteIp,
            HttpContext.RequestAborted);

        if (result is null)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Неверный логин или пароль",
                detail: "Проверьте введённые учётные данные.");
        }

        return Ok(result);
    }

    /// <summary>
    /// Текущий аутентифицированный пользователь из JWT.
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    public ActionResult<AuthUserInfo> Me()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var fullName = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        return Ok(new AuthUserInfo(userId, fullName, email, role));
    }
}
