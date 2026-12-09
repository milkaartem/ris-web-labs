using Backend.Dtos;
using Backend.Models;

namespace Backend.Data;

public record CreateAppealStoreResult(bool IsDuplicateNumber, Appeal? Appeal);

/// <summary>
/// Абстракция хранилища обращений и справочников между бизнес-логикой и EF Core.
/// </summary>
public interface IAppealStore
{
    Task<IReadOnlyList<AppealResponse>> QueryResponsesAsync(
        AppealStatus? status = null,
        int? serviceTypeId = null,
        int? onlyAuthorUserId = null,
        int? onlyAssigneeUserId = null,
        CancellationToken ct = default);

    Task<AppealResponse?> GetResponseByIdAsync(int id, CancellationToken ct = default);
    Task<Appeal?> FindTrackedByIdAsync(int id, CancellationToken ct = default);
    Task<bool> ActiveServiceTypeExistsAsync(int serviceTypeId, CancellationToken ct = default);
    Task<bool> UserExistsAsync(int userId, CancellationToken ct = default);
    Task<bool> UserInRoleExistsAsync(int userId, UserRole role, CancellationToken ct = default);

    Task<CreateAppealStoreResult> CreateWithNumberAsync(
        Appeal appeal,
        Func<int, string> numberFactory,
        CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);
}
