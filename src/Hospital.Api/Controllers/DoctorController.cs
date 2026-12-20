using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Hospital.Application.Common;
using Hospital.Application.Doctors;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class DoctorsController(
    IDoctorService service) : ControllerBase
{
    private ObjectResult ToActionResult<T>(
        ApiResponse<T> response)
    {
        return StatusCode(
            response.StatusCode,
            response);
    }

    private int? CurrentUserId()
    {
        var value =
            User.FindFirstValue(ClaimTypes.NameIdentifier)

            ?? User.FindFirstValue(
                JwtRegisteredClaimNames.Sub);

        return int.TryParse(value, out var id) && id > 0

            ? id

            : null;
    }

    // ==================== GET ALL ====================

    [HttpGet]
    [Authorize(Policy = "Permission:doctors.read")]
    public async Task<IActionResult> GetAll(
        CancellationToken ct)
    {
        return ToActionResult(
            await service.GetAllAsync(ct));
    }

    // ==================== GET BY ID ====================

    [HttpGet("{id:int}")]
    [Authorize(Policy = "Permission:doctors.read")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken ct)
    {
        return ToActionResult(
            await service.GetByIdAsync(id, ct));
    }

    // =====================================================
    // DOCTOR PERSONAL CLINIC ROOM - NEW
    // =====================================================

    [HttpGet("me/clinic-room")]
    [Authorize(Roles = "Doctor")]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetMyClinicRoom(
        CancellationToken ct)
    {
        var userId = CurrentUserId();

        if (userId is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetMyClinicRoomAsync(
                userId.Value,
                ct));
    }

    // ==================== ADMIN CREATE ====================

    [HttpPost]
    [Authorize(
        Roles = "Admin",
        Policy = "Permission:doctors.create")]
    public async Task<IActionResult> Create(
        [FromBody] CreateDoctorDto dto,
        CancellationToken ct)
    {
        return ToActionResult(
            await service.CreateAsync(dto, ct));
    }

    // ==================== ADMIN UPDATE ====================

    [HttpPut("{id:int}")]
    [Authorize(
        Roles = "Admin",
        Policy = "Permission:doctors.update")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateDoctorDto dto,
        CancellationToken ct)
    {
        return ToActionResult(
            await service.UpdateAsync(id, dto, ct));
    }

    // ==================== ADMIN DEACTIVATE ====================

    [HttpPatch("{id:int}/deactivate")]
    [Authorize(
        Roles = "Admin",
        Policy = "Permission:doctors.deactivate")]
    public async Task<IActionResult> Deactivate(
        int id,
        CancellationToken ct)
    {
        return ToActionResult(
            await service.DeactivateAsync(id, ct));
    }
}