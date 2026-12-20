using System.Security.Claims;
using Hospital.Application.Common;
using Hospital.Application.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class RolesController(IPermissionService service) : ControllerBase
{
    private ObjectResult ToActionResult<T>(ApiResponse<T> response)
    {
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("roles")]
    [Authorize(Policy = "Permission:roles.read")]
    public async Task<IActionResult> GetRoles(
        CancellationToken ct)
    {
        return ToActionResult(await service.GetRolesAsync(ct));
    }

    [HttpGet("roles/{roleId:int}/permissions")]
    [Authorize(Policy = "Permission:roles.read")]
    public async Task<IActionResult> GetRolePermissions(int roleId, CancellationToken ct)
    {
        return ToActionResult(await service.GetRolePermissionsAsync(roleId, ct));
    }

    [HttpPut("roles/{roleId:int}/permissions")]
    [Authorize(Policy = "Permission:roles.manage_permissions")]
    public async Task<IActionResult> UpdateRolePermissions(int roleId, [FromBody] UpdateRolePermissionsDto dto, CancellationToken ct)
    {
        return ToActionResult(await service.UpdateRolePermissionsAsync(roleId, dto, ct));
    }

    [HttpGet("users/{userId:int}/roles")]
    [Authorize(Policy = "Permission:users.read")]
    public async Task<IActionResult> GetUserRoles(int userId, CancellationToken ct)
    {
        return ToActionResult(await service.GetUserRolesAsync(userId, ct));
    }

    [HttpPut("users/{userId:int}/roles")]
    [Authorize(Policy = "Permission:users.assign_role")]
    public async Task<IActionResult> UpdateUserRoles(int userId, [FromBody] UpdateUserRolesDto dto, CancellationToken ct)
    {
        var actorIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(actorIdValue, out var actorId))
            return Unauthorized();

        return ToActionResult(await service.UpdateUserRolesAsync(userId, actorId, dto, ct));
    }
}