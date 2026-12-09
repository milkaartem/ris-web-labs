namespace Backend.Models;

/// <summary>
/// Роль пользователя в системе.
/// </summary>
public enum UserRole
{
    Student = 1,
    ViceDean = 2,
    Staff = 3
}

/// <summary>
/// Статус жизненного цикла обращения студента.
/// </summary>
public enum AppealStatus
{
    New = 1,
    InProgress = 2,
    Closed = 3,
    Cancelled = 4
}
