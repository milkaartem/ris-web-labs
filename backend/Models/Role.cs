namespace Backend.Models;

/// <summary>
/// Справочник ролей пользователей (таблица roles).
/// </summary>
public class Role
{
    public UserRole Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
}
