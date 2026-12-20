using Hospital.Application.Common;

namespace Hospital.Application.Permissions;

public interface IPermissionService
{
    Task<ApiResponse<List<RoleDto>>> GetRolesAsync(CancellationToken ct = default);

    Task<ApiResponse<List<PermissionDto>>> GetPermissionsAsync(CancellationToken ct = default);

    Task<ApiResponse<RolePermissionDto>> GetRolePermissionsAsync(int roleId, CancellationToken ct = default);

    Task<ApiResponse<RolePermissionDto>> UpdateRolePermissionsAsync(int roleId, UpdateRolePermissionsDto dto, CancellationToken ct = default);

    Task<ApiResponse<UserRoleDto>> GetUserRolesAsync(int userId, CancellationToken ct = default);

    Task<ApiResponse<UserRoleDto>> UpdateUserRolesAsync(int userId, int actorUserId, UpdateUserRolesDto dto,CancellationToken ct = default);
}