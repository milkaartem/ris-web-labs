namespace Backend.Models;

/// <summary>
/// Роль пользователя в системе (идентификатор соответствует таблице roles).
/// </summary>
public enum UserRole : short
{
    Student = 1,
    ViceDean = 2,
    Staff = 3
}

/// <summary>
/// Статус жизненного цикла обращения студента (идентификатор соответствует таблице appeal_statuses).
/// </summary>
public enum AppealStatus : short
{
    New = 1,
    InProgress = 2,
    Closed = 3,
    Cancelled = 4
}
