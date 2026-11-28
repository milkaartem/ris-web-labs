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

    public async Task<IReadOnlyList<AppealResponse>> GetAllAsync(string? status = null, int? serviceTypeId = null)
    {
        IQueryable<Appeal> query = _db.Appeals.AsNoTracking();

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

        var assigneeExists = await _db.Users.AnyAsync(u => u.Id == assigneeUserId);
        if (!assigneeExists)
        {
            return new AppealOperationResult<AppealResponse>(
                AppealOperationStatus.ValidationError,
                ErrorMessage: $"Сотрудник с assigneeUserId={assigneeUserId} не найден.");
        }

        appeal.AssigneeUserId = assigneeUserId;
        appeal.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return new AppealOperationResult<AppealResponse>(
            AppealOperationStatus.Success,
            Data: ToResponse(appeal));
    }

    public async Task<AppealOperationResult<AppealResponse>> UpdateStatusAsync(int id, string nextStatus, int? actorUserId)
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

        if (normalizedStatus == "InProgress")
        {
            if (appeal.Status != "New")
            {
                return new AppealOperationResult<AppealResponse>(
                    AppealOperationStatus.Conflict,
                    ErrorMessage: "Перевести в InProgress можно только обращение в статусе New.");
            }

            if (!appeal.AssigneeUserId.HasValue)
            {
                return new AppealOperationResult<AppealResponse>(
                    AppealOperationStatus.Conflict,
                    ErrorMessage: "Нельзя перевести обращение в работу, пока не назначен исполнитель.");
            }

            if (!actorUserId.HasValue || actorUserId.Value != appeal.AssigneeUserId.Value)
            {
                return new AppealOperationResult<AppealResponse>(
                    AppealOperationStatus.Conflict,
                    ErrorMessage: "Перевести обращение в работу может только назначенный исполнитель (заголовок X-User-Id).");
            }
        }

        if (normalizedStatus == "Closed")
        {
            if (appeal.Status != "InProgress")
            {
                return new AppealOperationResult<AppealResponse>(
                    AppealOperationStatus.Conflict,
                    ErrorMessage: "Закрыть можно только обращение, находящееся в статусе InProgress.");
            }

            if (!appeal.AssigneeUserId.HasValue || !actorUserId.HasValue || actorUserId.Value != appeal.AssigneeUserId.Value)
            {
                return new AppealOperationResult<AppealResponse>(
                    AppealOperationStatus.Conflict,
                    ErrorMessage: "Закрыть обращение может только назначенный исполнитель (заголовок X-User-Id).");
            }
        }

        if (normalizedStatus == "Cancelled")
        {
            var isAssignedStaff = appeal.AssigneeUserId.HasValue && actorUserId == appeal.AssigneeUserId.Value;
            var isDispatcherOrAuthor = actorUserId is 1 || actorUserId == appeal.CreatedByUserId;
            if (!isAssignedStaff && !isDispatcherOrAuthor)
            {
                return new AppealOperationResult<AppealResponse>(
                    AppealOperationStatus.Conflict,
                    ErrorMessage: "Отменить обращение может только назначенный исполнитель, автор или диспетчер (заголовок X-User-Id).");
            }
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
