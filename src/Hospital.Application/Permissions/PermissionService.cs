using Hospital.Application.Common;
using Hospital.Domain.Interfaces;

namespace Hospital.Application.Permissions;

public sealed class PermissionService(IPermissionRepository repo) : IPermissionService
{
    public async Task<ApiResponse<List<RoleDto>>> GetRolesAsync(CancellationToken ct = default)
    {
        var roles = await repo.GetRolesAsync(ct);

        var result = roles.Select(r => new RoleDto(
            r.Id, r.RoleName, r.Description
        )).ToList();

        return ApiResponse<List<RoleDto>>.Ok(result);
    }

    public async Task<ApiResponse<List<PermissionDto>>> GetPermissionsAsync(CancellationToken ct = default)
    {
        var permissions = await repo.GetPermissionsAsync(ct);

        var result = permissions.Select(p => new PermissionDto(
            p.Id, p.PermissionName, p.Description
        )).ToList();

        return ApiResponse<List<PermissionDto>>.Ok(result);
    }

    public async Task<ApiResponse<RolePermissionDto>> GetRolePermissionsAsync(int roleId, CancellationToken ct = default)
    {
        var role = await repo.GetRoleWithPermissionsAsync(
            roleId, ct);

        if (role is null)
            return ApiResponse<RolePermissionDto>.Fail(
                "Không tìm thấy Role.", 404);

        var result = new RolePermissionDto(
            role.Id,
            role.RoleName,
            role.RolePermissions
                .Select(rp => new PermissionDto(
                    rp.Permission.Id,
                    rp.Permission.PermissionName,
                    rp.Permission.Description))
                .ToList()
        );

        return ApiResponse<RolePermissionDto>.Ok(result);
    }

    public async Task<ApiResponse<RolePermissionDto>> UpdateRolePermissionsAsync(int roleId, UpdateRolePermissionsDto dto, CancellationToken ct = default)
    {
        ApiResponse<RolePermissionDto>? response = null;

        await repo.ExecuteInTransactionAsync(async token =>
        {
            var role = await repo.GetRoleWithPermissionsAsync(
                roleId, token);

            if (role is null)
            {
                response = ApiResponse<RolePermissionDto>.Fail(
                    "Không tìm thấy Role.", 404);
                return;
            }

            if (dto.PermissionIds is null ||
                dto.PermissionIds.Count !=
                    dto.PermissionIds.Distinct().Count())
            {
                response = ApiResponse<RolePermissionDto>.Fail(
                    "Danh sách Permission không hợp lệ.", 400);
                return;
            }

            var permissions = await repo.GetPermissionsByIdsAsync(
                dto.PermissionIds, token);

            if (permissions.Count != dto.PermissionIds.Count)
            {
                response = ApiResponse<RolePermissionDto>.Fail(
                    "Có Permission không tồn tại.", 400);
                return;
            }

            // Bảo vệ các quyền quản trị thiết yếu
            if (role.RoleName == "Admin")
            {
                string[] required =
                [
                    "users.assign_role",
                    "roles.read",
                    "permissions.read",
                    "roles.manage_permissions"
                ];

                var selected = permissions
                    .Select(p => p.PermissionName)
                    .ToHashSet();

                if (required.Any(p => !selected.Contains(p)))
                {
                    response =
                        ApiResponse<RolePermissionDto>.Fail(
                            "Không được bỏ quyền quản trị thiết yếu của Admin.",
                            409);
                    return;
                }
            }

            await repo.ReplaceRolePermissionsAsync(
                roleId, dto.PermissionIds, token);

            await repo.SaveChangesAsync(token);

            response = ApiResponse<RolePermissionDto>.Ok(
                new RolePermissionDto(
                    role.Id,
                    role.RoleName,
                    permissions.Select(p => new PermissionDto(
                        p.Id, p.PermissionName, p.Description
                    )).ToList()
                ),
                "Cập nhật Permission thành công."
            );
        }, ct);

        return response!;
    }

    public async Task<ApiResponse<UserRoleDto>> GetUserRolesAsync(int userId, CancellationToken ct = default)
    {
        var user = await repo.GetUserWithRolesAsync(
            userId, ct);

        if (user is null)
            return ApiResponse<UserRoleDto>.Fail(
                "Không tìm thấy User.", 404);

        var result = new UserRoleDto(
            user.Id,
            user.Username,
            user.UserRoles.Select(ur => new RoleDto(
                ur.Role.Id,
                ur.Role.RoleName,
                ur.Role.Description
            )).ToList()
        );

        return ApiResponse<UserRoleDto>.Ok(result);
    }

    public async Task<ApiResponse<UserRoleDto>> UpdateUserRolesAsync(int userId, int actorUserId, UpdateUserRolesDto dto, CancellationToken ct = default)
    {
        ApiResponse<UserRoleDto>? response = null;

        await repo.ExecuteInTransactionAsync(async token =>
        {
            var user = await repo.GetUserWithRolesAsync(
                userId, token);

            if (user is null)
            {
                response = ApiResponse<UserRoleDto>.Fail(
                    "Không tìm thấy User.", 404);
                return;
            }

            if (dto.RoleIds is null ||
                dto.RoleIds.Count == 0 ||
                dto.RoleIds.Count != dto.RoleIds.Distinct().Count())
            {
                response = ApiResponse<UserRoleDto>.Fail(
                    "Danh sách Role không hợp lệ.", 400);
                return;
            }

            var roles = await repo.GetRolesByIdsAsync(
                dto.RoleIds, token);

            if (roles.Count != dto.RoleIds.Count)
            {
                response = ApiResponse<UserRoleDto>.Fail(
                    "Có Role không tồn tại.", 400);
                return;
            }

            // Lấy Role hiện tại và Role được yêu cầu.
            var currentRoleIds = user.UserRoles
                .Select(ur => ur.RoleId)
                .OrderBy(id => id)
                .ToArray();

            var requestedRoleIds = dto.RoleIds
                .OrderBy(id => id)
                .ToArray();

            if (currentRoleIds.SequenceEqual(requestedRoleIds))
            {
                response = ApiResponse<UserRoleDto>.Ok(
                    new UserRoleDto(
                        user.Id,
                        user.Username,
                        roles.Select(r => new RoleDto(
                            r.Id,
                            r.RoleName,
                            r.Description
                        )).ToList()),
                    "Vai trò không thay đổi.");

                return;
            }

            // Không cho thay đổi Admin, Doctor, Patient
            // qua màn hình gán Role tổng quát.
            if (user.UserRoles.Any(ur =>
                    ur.Role.RoleName is "Admin" or "Doctor" or "Patient") ||
                roles.Any(r =>
                    r.RoleName is "Admin" or "Doctor" or "Patient"))
            {
                response = ApiResponse<UserRoleDto>.Fail(
                    "Không cho phép gán hoặc thay đổi Admin, " + "Doctor, Patient qua chức năng này.", 409);

                return;
            }

            // Chỉ cho chuyển đổi các Role có StaffProfile.
            if (user.StaffProfile is null ||
                roles.Count != 1 ||
                roles[0].RoleName is not
                    ("Receptionist" or "Technician" or "Pharmacist"))
            {
                response = ApiResponse<UserRoleDto>.Fail(
                    "Chỉ được chuyển giữa Receptionist, " + "Technician và Pharmacist.", 400);

                return;
            }

            await repo.ReplaceUserRolesAsync(
                userId, dto.RoleIds, token);

            await repo.SaveChangesAsync(token);

            response = ApiResponse<UserRoleDto>.Ok(
                new UserRoleDto(
                    user.Id,
                    user.Username,
                    roles.Select(r => new RoleDto(
                        r.Id, r.RoleName, r.Description
                    )).ToList()
                ),
                "Gán Role thành công."
            );
        }, ct);

        return response!;
    }
}