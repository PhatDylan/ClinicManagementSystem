using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;

public interface IPermissionRepository
{
    Task<List<Role>> GetRolesAsync(CancellationToken ct = default);
    Task<List<Permission>> GetPermissionsAsync(CancellationToken ct = default);
    Task<Role?> GetRoleWithPermissionsAsync(int roleId, CancellationToken ct = default);
    Task<User?> GetUserWithRolesAsync(int userId, CancellationToken ct = default);
    Task<bool> HasPermissionAsync(int userId, string permission, CancellationToken ct = default);
    Task<bool> HasOtherActiveAdminAsync(int userId, CancellationToken ct = default);
    Task<List<Role>> GetRolesByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
    Task<List<Permission>> GetPermissionsByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
    Task ReplaceRolePermissionsAsync(int roleId, IReadOnlyCollection<int> permissionIds, CancellationToken ct = default);
    Task ReplaceUserRolesAsync(int userId, IReadOnlyCollection<int> roleIds, CancellationToken ct = default);
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
    

}