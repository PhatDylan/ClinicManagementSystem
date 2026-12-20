using System.Security.Claims;
using Hospital.Application.Common;
using Hospital.Application.MedicalRecords;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class MedicalRecordsController(IMedicalRecordService service
) : ControllerBase
{
    private ObjectResult ToActionResult<T>(ApiResponse<T> response)
    {
        return StatusCode(response.StatusCode, response);
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var id)
            ? id
            : null;
    }

    // ==================== CREATE RECORD ====================

    [HttpPost]
    [Authorize(Policy = "Permission:medicalrecords.create")]
    public async Task<IActionResult> Create(
        [FromBody] CreateMedicalRecordDto dto,
        CancellationToken ct)
    {
        var actorId = GetCurrentUserId();

        if (actorId is null)
            return Unauthorized();

        return ToActionResult(
            await service.CreateAsync(
                actorId.Value, dto, ct));
    }

    // ==================== GET BY ID ====================

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken ct)
    {
        var actorId = GetCurrentUserId();

        if (actorId is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetByIdAsync(
                actorId.Value, id, ct));
    }

    // ==================== GET BY APPOINTMENT ====================

    [HttpGet("appointment/{appointmentId:int}")]
    public async Task<IActionResult> GetByAppointment(
        int appointmentId,
        CancellationToken ct)
    {
        var actorId = GetCurrentUserId();

        if (actorId is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetByAppointmentIdAsync(
                actorId.Value, appointmentId, ct));
    }

    // ==================== DOCTOR RECORDS ====================

    [HttpGet("doctor/me")]
    [Authorize(Policy = "Permission:medicalrecords.read")]
    public async Task<IActionResult> GetDoctorMine(
        CancellationToken ct)
    {
        var actorId = GetCurrentUserId();

        if (actorId is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetDoctorRecordsAsync(
                actorId.Value, ct));
    }

    // ==================== PATIENT HISTORY ====================

    [HttpGet("patient/me")]
    public async Task<IActionResult> GetMyHistory(
        CancellationToken ct)
    {
        var actorId = GetCurrentUserId();

        if (actorId is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetPatientHistoryAsync(
                actorId.Value, ct));
    }

    // ==================== UPDATE RECORD ====================

    [HttpPut("{id:int}")]
    [Authorize(Policy = "Permission:medicalrecords.update")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateMedicalRecordDto dto,
        CancellationToken ct)
    {
        var actorId = GetCurrentUserId();

        if (actorId is null)
            return Unauthorized();

        return ToActionResult(
            await service.UpdateAsync(
                actorId.Value, id, dto, ct));
    }

    // ==================== COMPLETE RECORD ====================

    [HttpPatch("{id:int}/complete")]
    [Authorize(Policy = "Permission:medicalrecords.complete")]
    public async Task<IActionResult> Complete(
        int id,
        CancellationToken ct)
    {
        var actorId = GetCurrentUserId();

        if (actorId is null)
            return Unauthorized();

        return ToActionResult(
            await service.CompleteAsync(
                actorId.Value, id, ct));
    }

    // =====================================================
    // FOLLOW-UP - PREVIOUS MEDICAL RECORD
    // =====================================================

    [HttpGet("{id:int}/previous")]
    [Authorize(
        Roles = "Doctor",
        Policy = "Permission:medicalrecords.read")]
    public async Task<IActionResult> GetPrevious(
        int id,
        CancellationToken ct)
    {
        var actorId = GetCurrentUserId();

        if (actorId is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetPreviousMedicalRecordAsync(
                actorId.Value, id, ct));
    }
}