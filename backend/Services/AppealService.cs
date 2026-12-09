using Backend.Data;
using Backend.Dtos;
using Backend.Models;

namespace Backend.Services;

/// <summary>
/// Реализация правил процесса и управления обращениями поверх <see cref="IAppealStore"/>.
/// </summary>
public class AppealService : IAppealService
{
    private readonly IAppealStore _store;

    public AppealService(IAppealStore store)
    {
        _store = store;
    }

    public async Task<IReadOnlyList<AppealResponse>> GetAllAsync(
        string? status = null,
        int? serviceTypeId = null,
        int? onlyAuthorUserId = null,
        int? onlyAssigneeUserId = null)
    {
        AppealStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!TryParseStatus(status, out var validStatus))
            {
                return Array.Empty<AppealResponse>();
            }

            parsedStatus = validStatus;
        }

        return await _store.QueryResponsesAsync(parsedStatus, serviceTypeId, onlyAuthorUserId, onlyAssigneeUserId);
    }

    public Task<AppealResponse?> GetByIdAsync(int id)
    {
        return _store.GetResponseByIdAsync(id);
    }

    public async Task<AppealOperationResult<AppealResponse>> CreateAsync(CreateAppealRequest request, int createdByUserId)
    {
        var serviceTypeExists = await _store.ActiveServiceTypeExistsAsync(request.ServiceTypeId);
        if (!serviceTypeExists)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.ValidationError,
                ErrorMessage: $"Категория услуги с serviceTypeId={request.ServiceTypeId} не найдена в справочнике.");
        }

        var authorExists = await _store.UserExistsAsync(createdByUserId);
        if (!authorExists)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.ValidationError,
                ErrorMessage: $"Пользователь-автор с id={createdByUserId} не найден.");
        }

        var now = DateTimeOffset.UtcNow;
        var appeal = new Appeal
        {
            Number = $"TMP-{Guid.NewGuid():N}",
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            ServiceTypeId = request.ServiceTypeId,
            Status = AppealStatus.New,
            CreatedByUserId = createdByUserId,
            AssigneeUserId = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        var storeResult = await _store.CreateWithNumberAsync(appeal, id => $"ОБР-{now.Year}-{id:D4}");
        if (storeResult.IsDuplicateNumber || storeResult.Appeal is null)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Conflict,
                ErrorMessage: "Обращение с таким регистрационным номером уже существует.");
        }

        return new AppealOperationResult<AppealResponse>(
            AppealOperationStatus.Success,
            Data: ToResponse(storeResult.Appeal));
    }

    public async Task<AppealOperationResult<AppealResponse>> AssignAsync(int id, int assigneeUserId)
    {
        var appeal = await _store.FindTrackedByIdAsync(id);
        if (appeal is null)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.NotFound,
                ErrorMessage: $"Обращение с id={id} не найдено.");
        }

        if (appeal.Status != AppealStatus.New)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Conflict,
                ErrorMessage: "Назначение исполнителя доступно только для обращения в статусе New.");
        }

        var assigneeIsStaff = await _store.UserInRoleExistsAsync(assigneeUserId, UserRole.Staff);
        if (!assigneeIsStaff)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.ValidationError,
                ErrorMessage: $"Сотрудник деканата (роль Staff) с assigneeUserId={assigneeUserId} не найден.");
        }

        appeal.AssigneeUserId = assigneeUserId;
        appeal.UpdatedAt = DateTimeOffset.UtcNow;

        await _store.SaveChangesAsync();

        return new AppealOperationResult<AppealResponse>(
            AppealOperationStatus.Success,
            Data: ToResponse(appeal));
    }

    public async Task<AppealOperationResult<AppealResponse>> UpdateStatusAsync(
        int id,
        string nextStatus,
        int actorUserId,
        UserRole actorRole)
    {
        if (!TryParseStatus(nextStatus, out var targetStatus))
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.ValidationError,
                ErrorMessage: "Недопустимый код статуса. Разрешены только: New, InProgress, Closed, Cancelled.");
        }

        var appeal = await _store.FindTrackedByIdAsync(id);
        if (appeal is null)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.NotFound,
                ErrorMessage: $"Обращение с id={id} не найдено.");
        }

        if (actorRole == UserRole.ViceDean)
        {
            if (targetStatus != AppealStatus.Cancelled)
            {
                return new AppealOperationResult<AppealResponse>(
                    AppealOperationStatus.Forbidden,
                    ErrorMessage: "Заместитель декана может переводить обращение только в статус Cancelled.");
            }
        }
        else if (actorRole == UserRole.Staff)
        {
            // Проверка владельца объекта: сотрудник может менять статус только назначенного ему обращения.
            if (!appeal.AssigneeUserId.HasValue || appeal.AssigneeUserId.Value != actorUserId)
            {
                return new AppealOperationResult<AppealResponse>(
                    AppealOperationStatus.Forbidden,
                    ErrorMessage: "Нельзя изменить статус чужого или неназначенного обращения (доступ разрешён только назначенному исполнителю).");
            }
        }
        else
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Forbidden,
                ErrorMessage: "Недостаточно прав для изменения статуса обращения.");
        }

        if (appeal.Status is AppealStatus.Closed or AppealStatus.Cancelled)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Conflict,
                ErrorMessage: "Нельзя изменить статус завершённого или отменённого обращения.");
        }

        if (targetStatus == AppealStatus.New)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Conflict,
                ErrorMessage: "Нельзя вернуть обращение обратно в статус New.");
        }

        if (targetStatus == AppealStatus.InProgress && appeal.Status != AppealStatus.New)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Conflict,
                ErrorMessage: "Перевести в InProgress можно только обращение в статусе New.");
        }

        if (targetStatus == AppealStatus.Closed && appeal.Status != AppealStatus.InProgress)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Conflict,
                ErrorMessage: "Закрыть можно только обращение, находящееся в статусе InProgress.");
        }

        appeal.Status = targetStatus;
        appeal.UpdatedAt = DateTimeOffset.UtcNow;

        await _store.SaveChangesAsync();

        return new AppealOperationResult<AppealResponse>(
            AppealOperationStatus.Success,
            Data: ToResponse(appeal));
    }

    private static bool TryParseStatus(string? raw, out AppealStatus status)
    {
        var trimmed = raw?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(trimmed) || int.TryParse(trimmed, out _))
        {
            status = default;
            return false;
        }

        return Enum.TryParse(trimmed, ignoreCase: false, out status) && Enum.IsDefined(status);
    }

    private static AppealResponse ToResponse(Appeal appeal) => new()
    {
        Id = appeal.Id,
        Number = appeal.Number,
        Title = appeal.Title,
        Description = appeal.Description,
        ServiceTypeId = appeal.ServiceTypeId,
        Status = appeal.Status.ToString(),
        CreatedByUserId = appeal.CreatedByUserId,
        AssigneeUserId = appeal.AssigneeUserId,
        CreatedAt = appeal.CreatedAt,
        UpdatedAt = appeal.UpdatedAt
    };
}
