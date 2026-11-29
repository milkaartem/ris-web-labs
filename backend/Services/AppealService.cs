using Backend.Data;
using Backend.Dtos;
using Backend.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Backend.Services;

/// <summary>
/// Реализация правил процесса и персистентного хранения обращений в PostgreSQL через EF Core.
/// </summary>
public class AppealService : IAppealService
{
    private static readonly HashSet<string> AllowedStatuses = new(StringComparer.Ordinal)
    {
        "New",
        "InProgress",
        "Closed",
        "Cancelled"
    };

    private readonly AppDbContext _db;

    public AppealService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AppealResponse>> GetAllAsync(
        string? status = null,
        int? serviceTypeId = null,
        int? onlyAuthorUserId = null)
    {
        IQueryable<Appeal> query = _db.Appeals.AsNoTracking();

        if (onlyAuthorUserId.HasValue)
        {
            var authorId = onlyAuthorUserId.Value;
            query = query.Where(a => a.CreatedByUserId == authorId);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim();
            query = query.Where(a => a.Status == normalizedStatus);
        }

        if (serviceTypeId.HasValue)
        {
            var targetServiceTypeId = serviceTypeId.Value;
            query = query.Where(a => a.ServiceTypeId == targetServiceTypeId);
        }

        var list = await query
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        return list.Select(ToResponse).ToList();
    }

    public async Task<AppealResponse?> GetByIdAsync(int id)
    {
        var appeal = await _db.Appeals
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);

        return appeal is null ? null : ToResponse(appeal);
    }

    public async Task<AppealOperationResult<AppealResponse>> CreateAsync(CreateAppealRequest request, int createdByUserId)
    {
        var serviceTypeExists = await _db.ServiceTypes
            .AnyAsync(s => s.Id == request.ServiceTypeId && s.IsActive);

        if (!serviceTypeExists)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.ValidationError,
                ErrorMessage: $"Категория услуги с serviceTypeId={request.ServiceTypeId} не найдена в справочнике.");
        }

        var authorExists = await _db.Users.AnyAsync(u => u.Id == createdByUserId);
        if (!authorExists)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.ValidationError,
                ErrorMessage: $"Пользователь-автор с id={createdByUserId} не найден.");
        }

        var now = DateTime.UtcNow;
        var appeal = new Appeal
        {
            Number = $"TMP-{Guid.NewGuid():N}",
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            ServiceTypeId = request.ServiceTypeId,
            Status = "New",
            CreatedByUserId = createdByUserId,
            AssigneeUserId = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            _db.Appeals.Add(appeal);
            await _db.SaveChangesAsync();

            appeal.Number = $"ОБР-2026-{appeal.Id:D4}";
            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Success,
                Data: ToResponse(appeal));
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await transaction.RollbackAsync();
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Conflict,
                ErrorMessage: "Обращение с таким регистрационным номером уже существует.");
        }
    }

    public async Task<AppealOperationResult<AppealResponse>> AssignAsync(int id, int assigneeUserId)
    {
        var appeal = await _db.Appeals.FirstOrDefaultAsync(a => a.Id == id);
        if (appeal is null)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.NotFound,
                ErrorMessage: $"Обращение с id={id} не найдено.");
        }

        if (appeal.Status is "Closed" or "Cancelled")
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Conflict,
                ErrorMessage: "Нельзя назначить исполнителя для завершённого или отменённого обращения.");
        }

        var assigneeIsStaff = await _db.Users
            .AnyAsync(u => u.Id == assigneeUserId && u.Role == "Staff");
        if (!assigneeIsStaff)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.ValidationError,
                ErrorMessage: $"Сотрудник деканата (роль Staff) с assigneeUserId={assigneeUserId} не найден.");
        }

        appeal.AssigneeUserId = assigneeUserId;
        appeal.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return new AppealOperationResult<AppealResponse>(
            AppealOperationStatus.Success,
            Data: ToResponse(appeal));
    }

    public async Task<AppealOperationResult<AppealResponse>> UpdateStatusAsync(int id, string nextStatus, int actorUserId)
    {
        var normalizedStatus = nextStatus?.Trim() ?? string.Empty;
        if (!AllowedStatuses.Contains(normalizedStatus))
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.ValidationError,
                ErrorMessage: "Недопустимый код статуса. Разрешены только: New, InProgress, Closed, Cancelled.");
        }

        var appeal = await _db.Appeals.FirstOrDefaultAsync(a => a.Id == id);
        if (appeal is null)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.NotFound,
                ErrorMessage: $"Обращение с id={id} не найдено.");
        }

        // Проверка владельца объекта: сотрудник может менять статус только назначенного ему обращения.
        if (!appeal.AssigneeUserId.HasValue || appeal.AssigneeUserId.Value != actorUserId)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Forbidden,
                ErrorMessage: "Нельзя изменить статус чужого или неназначенного обращения (доступ разрешён только назначенному исполнителю).");
        }

        if (appeal.Status is "Closed" or "Cancelled")
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Conflict,
                ErrorMessage: "Нельзя изменить статус завершённого или отменённого обращения.");
        }

        if (normalizedStatus == "New")
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Conflict,
                ErrorMessage: "Нельзя вернуть обращение обратно в статус New.");
        }

        if (normalizedStatus == "InProgress" && appeal.Status != "New")
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Conflict,
                ErrorMessage: "Перевести в InProgress можно только обращение в статусе New.");
        }

        if (normalizedStatus == "Closed" && appeal.Status != "InProgress")
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.Conflict,
                ErrorMessage: "Закрыть можно только обращение, находящееся в статусе InProgress.");
        }

        appeal.Status = normalizedStatus;
        appeal.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return new AppealOperationResult<AppealResponse>(
            AppealOperationStatus.Success,
            Data: ToResponse(appeal));
    }

    private static AppealResponse ToResponse(Appeal appeal) => new()
    {
        Id = appeal.Id,
        Number = appeal.Number,
        Title = appeal.Title,
        Description = appeal.Description,
        ServiceTypeId = appeal.ServiceTypeId,
        Status = appeal.Status,
        CreatedByUserId = appeal.CreatedByUserId,
        AssigneeUserId = appeal.AssigneeUserId,
        CreatedAt = appeal.CreatedAt,
        UpdatedAt = appeal.UpdatedAt
    };
}
