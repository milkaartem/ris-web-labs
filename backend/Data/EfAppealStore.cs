using Backend.Dtos;
using Backend.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Backend.Data;

/// <summary>
/// Реализация <see cref="IAppealStore"/> на базе EF Core и PostgreSQL с SQL-проекциями в DTO.
/// </summary>
public class EfAppealStore : IAppealStore
{
    private readonly AppDbContext _db;

    public EfAppealStore(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AppealResponse>> QueryResponsesAsync(
        AppealStatus? status = null,
        int? serviceTypeId = null,
        int? onlyAuthorUserId = null,
        int? onlyAssigneeUserId = null,
        CancellationToken ct = default)
    {
        IQueryable<Appeal> query = _db.Appeals.AsNoTracking();

        if (onlyAuthorUserId.HasValue)
        {
            var authorId = onlyAuthorUserId.Value;
            query = query.Where(a => a.CreatedByUserId == authorId);
        }

        if (onlyAssigneeUserId.HasValue)
        {
            var assigneeId = onlyAssigneeUserId.Value;
            query = query.Where(a => a.AssigneeUserId == assigneeId);
        }

        if (status.HasValue)
        {
            var targetStatus = status.Value;
            query = query.Where(a => a.Status == targetStatus);
        }

        if (serviceTypeId.HasValue)
        {
            var targetServiceTypeId = serviceTypeId.Value;
            query = query.Where(a => a.ServiceTypeId == targetServiceTypeId);
        }

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AppealResponse
            {
                Id = a.Id,
                Number = a.Number,
                Title = a.Title,
                Description = a.Description,
                ServiceTypeId = a.ServiceTypeId,
                Status = a.StatusRef!.Code,
                StatusTitle = a.StatusRef!.Title,
                CreatedByUserId = a.CreatedByUserId,
                AssigneeUserId = a.AssigneeUserId,
                CreatedAt = a.CreatedAt,
                UpdatedAt = a.UpdatedAt
            })
            .ToListAsync(ct);
    }

    public async Task<AppealResponse?> GetResponseByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Appeals
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AppealResponse
            {
                Id = a.Id,
                Number = a.Number,
                Title = a.Title,
                Description = a.Description,
                ServiceTypeId = a.ServiceTypeId,
                Status = a.StatusRef!.Code,
                StatusTitle = a.StatusRef!.Title,
                CreatedByUserId = a.CreatedByUserId,
                AssigneeUserId = a.AssigneeUserId,
                CreatedAt = a.CreatedAt,
                UpdatedAt = a.UpdatedAt
            })
            .FirstOrDefaultAsync(ct);
    }

    public Task<Appeal?> FindTrackedByIdAsync(int id, CancellationToken ct = default)
    {
        return _db.Appeals.FirstOrDefaultAsync(a => a.Id == id, ct);
    }

    public Task<bool> ActiveServiceTypeExistsAsync(int serviceTypeId, CancellationToken ct = default)
    {
        return _db.ServiceTypes.AnyAsync(s => s.Id == serviceTypeId && s.IsActive, ct);
    }

    public Task<bool> UserExistsAsync(int userId, CancellationToken ct = default)
    {
        return _db.Users.AnyAsync(u => u.Id == userId, ct);
    }

    public Task<bool> UserInRoleExistsAsync(int userId, UserRole role, CancellationToken ct = default)
    {
        return _db.Users.AnyAsync(u => u.Id == userId && u.Role == role, ct);
    }

    public async Task<CreateAppealStoreResult> CreateWithNumberAsync(
        Appeal appeal,
        Func<int, string> numberFactory,
        CancellationToken ct = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            _db.Appeals.Add(appeal);
            await _db.SaveChangesAsync(ct);

            appeal.Number = numberFactory(appeal.Id);
            await _db.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);
            return new CreateAppealStoreResult(false, appeal);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await transaction.RollbackAsync(ct);
            return new CreateAppealStoreResult(true, null);
        }
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        return _db.SaveChangesAsync(ct);
    }
}
