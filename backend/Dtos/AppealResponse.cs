namespace Backend.Dtos;

/// <summary>
/// Выходной контракт представления обращения для клиента.
/// </summary>
public class AppealResponse
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int ServiceTypeId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string StatusTitle { get; set; } = string.Empty;
    public int CreatedByUserId { get; set; }
    public int? AssigneeUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
