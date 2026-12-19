namespace Backend.Models;

/// <summary>
/// Пользователь системы (студент, заместитель декана, сотрудник деканата).
/// </summary>
public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Student;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }

    public Role? RoleRef { get; set; }
}
