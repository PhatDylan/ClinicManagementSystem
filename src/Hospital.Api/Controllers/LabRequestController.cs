
using System.Security.Claims;
using Hospital.Application.Common;
using Hospital.Application.LabRequests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/lab-requests")]
[Authorize]
public sealed class LabRequestsController(ILabRequestService service) : ControllerBase
{
    private ObjectResult ToActionResult<T>(ApiResponse<T> response)
    {
        return StatusCode(response.StatusCode, response);
    }

    private int? CurrentUserId()
    {
        var value = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var id)
            ? id : null;
    }

    // Doctor tạo một phiếu gồm một hoặc nhiều xét nghiệm.
    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [Authorize(Policy = "Permission:serviceorders.create")]
    public async Task<IActionResult> Create([FromBody] CreateLabRequestDto dto, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.CreateRequestAsync(actor.Value, dto, ct));
    }

    // Doctor xem các phiếu thuộc hồ sơ mình phụ trách.
    [HttpGet("medical-record/{medicalRecordId:int}")]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> GetByMedicalRecord(int medicalRecordId, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.GetByMedicalRecordAsync(actor.Value, medicalRecordId, ct));
    }

    // Doctor được phân công hoặc Technician đang hoạt động.
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Doctor,Technician")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.GetRequestAsync(actor.Value, id, ct));
    }
}
