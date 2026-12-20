using Hospital.Application.Common;
using Hospital.Application.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class PermissionsController(IPermissionService service) : ControllerBase
{
    private ObjectResult ToActionResult<T>(ApiResponse<T> response)
    {
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet]
    [Authorize(Policy = "Permission:permissions.read")]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        return ToActionResult(await service.GetPermissionsAsync(ct));
    }
}