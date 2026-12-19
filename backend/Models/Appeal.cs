namespace Backend.Models;

/// <summary>
/// Сущность электронного обращения студента в деканат.
/// </summary>
public class Appeal
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public AppealStatus Status { get; set; } = AppealStatus.New;
    public int ServiceTypeId { get; set; }
    public int CreatedByUserId { get; set; }
    public int? AssigneeUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ServiceType? ServiceType { get; set; }
    public AppealStatusEntity? StatusRef { get; set; }
    public User? CreatedByUser { get; set; }
    public User? AssigneeUser { get; set; }
}
