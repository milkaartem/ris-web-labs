using Backend.Dtos;
using Backend.Models;

namespace Backend.Services;

public enum AppealOperationStatus
{
    Success,
    NotFound,
    ValidationError,
    Forbidden,
    Conflict
}

public record AppealOperationResult<T>(
    AppealOperationStatus Status,
    T? Data = default,
    string? ErrorMessage = null);

/// <summary>
/// Контракт сервиса управления обращениями студентов через PostgreSQL.
/// </summary>
public interface IAppealService
{
    Task<IReadOnlyList<AppealResponse>> GetAllAsync(
        string? status = null,
        int? serviceTypeId = null,
        int? onlyAuthorUserId = null,
        int? onlyAssigneeUserId = null);

    Task<AppealResponse?> GetByIdAsync(int id);
    Task<AppealOperationResult<AppealResponse>> CreateAsync(CreateAppealRequest request, int createdByUserId);
    Task<AppealOperationResult<AppealResponse>> AssignAsync(int id, int assigneeUserId);
    Task<AppealOperationResult<AppealResponse>> UpdateStatusAsync(int id, string nextStatus, int actorUserId, UserRole actorRole);
}
