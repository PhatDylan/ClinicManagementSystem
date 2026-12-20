using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Hospital.Application.Appointments;
using Hospital.Application.Common;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class DoctorSchedulesController(
    IAppointmentService service) : ControllerBase
{
    private int? CurrentUserId()
    {
        var value =
            User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var id) && id > 0
            ? id
            : null;
    }

    private ObjectResult ToActionResult<T>(
        ApiResponse<T> response)
    {
        return StatusCode(
            response.StatusCode,
            response);
    }

    [HttpGet("all")]
    [Authorize(Policy = "Permission:schedules.read")]
    public async Task<IActionResult> GetAll()
    {
        return ToActionResult(
            await service.GetAllSchedulesAsync());
    }

    [HttpGet("{doctorId:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetSchedules(int doctorId)
    {
        return ToActionResult(
            await service.GetSchedulesAsync(doctorId));
    }

    // ==================== CREATE / ASSIGN ROOM ====================

    [HttpPost]
    [Authorize(
        Roles = "Admin",
        Policy = "Permission:schedules.manage")]
    public async Task<IActionResult> Create(
        [FromBody] SaveDoctorScheduleDto dto)
    {
        return ToActionResult(
            await service.CreateScheduleAsync(dto));
    }

    // ==================== UPDATE ROOM / SCHEDULE ====================

    [HttpPut("{id:int}")]
    [Authorize(
        Roles = "Admin",
        Policy = "Permission:schedules.manage")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] SaveDoctorScheduleDto dto)
    {
        return ToActionResult(
            await service.UpdateScheduleAsync(id, dto));
    }

    [HttpGet("{id:int}/dispatch-context")]
    [Authorize(
        Roles = "Admin",
        Policy = "Permission:schedules.manage")]
    public async Task<IActionResult> GetDispatchContext(
        int id,
        [FromQuery] DateOnly date)
    {
        return ToActionResult(
            await service.GetDispatchContextAsync(id, date));
    }

    [HttpPost("{id:int}/dispatch")]
    [Authorize(
        Roles = "Admin",
        Policy = "Permission:schedules.manage")]
    public async Task<IActionResult> Dispatch(
        int id,
        [FromBody] DispatchDoctorScheduleRequest request)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.DispatchScheduleAsync(
                id,
                actor.Value,
                request));
    }

    // ==================== DEACTIVATE ====================

    [HttpPatch("{id:int}/deactivate")]
    [Authorize(
        Roles = "Admin",
        Policy = "Permission:schedules.manage")]
    public async Task<IActionResult> Deactivate(int id)
    {
        return ToActionResult(
            await service.DeactivateScheduleAsync(id));
    }
}