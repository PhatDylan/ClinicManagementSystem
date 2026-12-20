using System.ComponentModel.DataAnnotations;

namespace Hospital.Application.Permissions;

public sealed record RoleDto(
    int Id,
    string RoleName,
    string? Description
);

public sealed record PermissionDto(
    int Id,
    string PermissionName,
    string? Description
);

public sealed record RolePermissionDto(
    int RoleId,
    string RoleName,
    List<PermissionDto> Permissions
);

public sealed record UserRoleDto(
    int UserId,
    string Username,
    List<RoleDto> Roles
);

public sealed class UpdateRolePermissionsDto
{
    [Required]
    public List<int> PermissionIds { get; set; } = [];
}

public sealed class UpdateUserRolesDto
{
    [Required]
    public List<int> RoleIds { get; set; } = [];
}