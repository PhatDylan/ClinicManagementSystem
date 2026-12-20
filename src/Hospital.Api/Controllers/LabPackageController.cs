
using System.Security.Claims;
using Hospital.Application.Common;
using Hospital.Application.LabRequests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/lab-packages")]
[Authorize]
public sealed class LabPackagesController(ILabRequestService service) : ControllerBase
{
    private ObjectResult ToActionResult<T>(ApiResponse<T> response)
    {
        return StatusCode(response.StatusCode, response);
    }

    private int? CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var id) ? id : null;
    }

    // Admin và Doctor xem các gói đang hoạt động.
    [HttpGet]
    [Authorize(Roles = "Admin,Doctor")]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        return ToActionResult(await service.GetPackagesAsync(ct));
    }

    // Admin tạo gói từ các xét nghiệm có sẵn.
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateLabPackageDto dto, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.CreatePackageAsync(actor.Value, dto, ct));
    }

    // Ngừng sử dụng gói, không xóa lịch sử cũ.
    [HttpPatch("{id:int}/disable")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Disable(int id, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.DisablePackageAsync(actor.Value, id, ct));
    }
}
