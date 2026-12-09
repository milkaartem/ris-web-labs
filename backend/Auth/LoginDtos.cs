using System.ComponentModel.DataAnnotations;

namespace Backend.Auth;

/// <summary>
/// Запрос на вход пользователя по логину (email) и паролю.
/// </summary>
public class LoginRequest
{
    [Required(ErrorMessage = "Укажите логин (email).")]
    [MaxLength(120, ErrorMessage = "Логин не может превышать 120 символов.")]
    public string Login { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите пароль.")]
    [MinLength(1, ErrorMessage = "Пароль не может быть пустым.")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Сведения об аутентифицированном пользователе.
/// </summary>
public record AuthUserInfo(
    int Id,
    string FullName,
    string Email,
    string Role);

/// <summary>
/// Ответ сервера при успешной аутентификации (JWT Bearer).
/// </summary>
public record LoginResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAt,
    AuthUserInfo User);
