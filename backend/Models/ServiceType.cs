namespace Backend.Models;

/// <summary>
/// Категория академической услуги деканата (справочник).
/// </summary>
public class ServiceType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
