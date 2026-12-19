namespace Backend.Models;

/// <summary>
/// Справочник статусов жизненного цикла обращения (таблица appeal_statuses).
/// </summary>
public class AppealStatusEntity
{
    public AppealStatus Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
}
