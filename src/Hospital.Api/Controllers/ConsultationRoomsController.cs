using Hospital.Application.Common;
using Hospital.Application.ConsultationRooms;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/clinic-rooms")]
[Authorize(Roles = "Admin")]
public sealed class ConsultationRoomsController(
    IConsultationRoomService service)
    : ControllerBase
{
    private ObjectResult ToActionResult<T>(
        ApiResponse<T> response)
    {
        return StatusCode(
            response.StatusCode,
            response);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return ToActionResult(
            await service.GetAllAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        return ToActionResult(
            await service.GetByIdAsync(id));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateConsultationRoomDto dto)
    {
        return ToActionResult(
            await service.CreateAsync(dto));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateConsultationRoomDto dto)
    {
        return ToActionResult(
            await service.UpdateAsync(id, dto));
    }

    [HttpPatch("{id:int}/activate")]
    public async Task<IActionResult> Activate(int id)
    {
        return ToActionResult(
            await service.ChangeStatusAsync(id, true));
    }

    [HttpPatch("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(int id)
    {
        return ToActionResult(
            await service.ChangeStatusAsync(id, false));
    }

    [HttpGet("available")]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetAvailableRooms(
        [FromQuery] DayOfWeek day,
        [FromQuery] TimeOnly start,
        [FromQuery] TimeOnly end,
        [FromQuery] int? excludeScheduleId)
    {
        return ToActionResult(
            await service.GetAvailableRoomsAsync(
                day,
                start,
                end,
                excludeScheduleId));
    }
}