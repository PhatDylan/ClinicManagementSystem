using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Hospital.Application.Appointments;
using Hospital.Application.Common;
using Hospital.Application.MedicalRecords;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class AppointmentsController(
    IAppointmentService service,
    IMedicalRecordService medicalRecordService)
    : ControllerBase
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
            User.FindFirstValue(JwtRegisteredClaimNames.Sub)

            ?? User.FindFirstValue(
                ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var id) && id > 0

            ? id

            : null;
    }

    private bool IsReceptionist =>
        User.IsInRole("Receptionist");

    // ==================== GET ALL ====================

    [HttpGet("all")]
    [Authorize(Policy = "Permission:appointments.read")]
    public async Task<IActionResult> GetAll(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        return ToActionResult(
            await service.GetAllAsync(from, to));
    }

    // ==================== PATIENT APPOINTMENTS ====================

    [HttpGet("patient/me")]
    [Authorize(Roles = "Patient")]
    public async Task<IActionResult> GetMine()
    {
        var id = CurrentUserId();

        if (id is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetMyAppointmentsAsync(id.Value));
    }

    // ==================== DOCTOR APPOINTMENTS ====================

    [HttpGet("doctor/me")]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> GetDoctorMine()
    {
        var id = CurrentUserId();

        if (id is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetDoctorAppointmentsAsync(id.Value));
    }

    // ==================== AVAILABLE BOOKING SLOTS ====================

    [HttpGet("available-slots")]
    [Authorize(Roles = "Patient,Receptionist")]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetAvailableSlots(
        [FromQuery] int doctorId,
        [FromQuery] int? patientId,
        [FromQuery] DateOnly? date,
        [FromQuery] int? excludeAppointmentId)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetAvailableSlotsAsync(
                doctorId,
                actor.Value,
                IsReceptionist,
                patientId,
                date,
                excludeAppointmentId));
    }

    // ==================== COUNTER BOOKING ====================

    [HttpPost]
    [Authorize(
        Roles = "Receptionist",
        Policy = "Permission:appointments.create")]
    public async Task<IActionResult> Create(
        [FromBody] CreateAppointmentDto dto)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.CreateAsync(
                dto,
                actor.Value));
    }

    [HttpPatch("{id:int}/reschedule")]
    [Authorize(
        Roles = "Receptionist",
        Policy = "Permission:appointments.update")]
    [EndpointSummary("Reschedule one booked appointment")]
    [EndpointDescription(
        "Moves a booked appointment to an available slot in the same specialty, " +
        "updates its doctor and room history, and notifies the patient.")]
    [ProducesResponseType(
        typeof(ApiResponse<AppointmentDto>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ApiResponse<AppointmentDto>),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ApiResponse<AppointmentDto>),
        StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RescheduleBookedAppointment(
        int id,
        [FromBody] RescheduleBookedAppointmentDto request)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.RescheduleBookedAppointmentAsync(
                id,
                actor.Value,
                true,
                request));
    }

    [HttpPatch("patient/me/{id:int}/reschedule")]
    [Authorize(Roles = "Patient")]
    [EndpointSummary("Reschedule the signed-in patient's appointment")]
    [EndpointDescription(
        "Moves a future, booked appointment owned by the signed-in patient " +
        "to an available slot and notifies receptionists.")]
    public async Task<IActionResult> RescheduleMine(
        int id,
        [FromBody] RescheduleBookedAppointmentDto request)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.RescheduleBookedAppointmentAsync(
                id,
                actor.Value,
                false,
                request));
    }

    [HttpPatch("close-day/missed")]
    [Authorize(
        Roles = "Receptionist",
        Policy = "Permission:appointments.cancel")]
    [EndpointSummary("Mark past unchecked appointments as missed")]
    [EndpointDescription(
        "Marks today's booked appointments whose start time has passed " +
        "and that have no check-in as missed.")]
    public async Task<IActionResult> CloseDayMissed(
        [FromQuery] DateOnly? date)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.CloseMissedAppointmentsAsync(
                actor.Value,
                date));
    }

    // ==================== ONLINE BOOKING ====================

    [HttpPost("patient/me")]
    [Authorize(Roles = "Patient")]
    public async Task<IActionResult> BookForMe(
        [FromBody] PatientBookAppointmentDto dto)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.BookForPatientAsync(
                actor.Value,
                dto));
    }

    // ==================== CHECK-IN ====================

    [HttpPatch("{id:int}/checkin")]
    [Authorize(Policy = "Permission:appointments.checkin")]
    public async Task<IActionResult> CheckIn(int id)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.ChangeStatusAsync(
                id,
                actor.Value,
                "checkin",
                true));
    }

    // ==================== DOCTOR START ====================

    [HttpPatch("{id:int}/start")]
    [Authorize(Policy = "Permission:appointments.start")]
    public async Task<IActionResult> Start(int id)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.ChangeStatusAsync(
                id,
                actor.Value,
                "start",
                false));
    }

    // ==================== DOCTOR COMPLETE ====================

    [HttpPatch("{id:int}/complete")]
    [Authorize(Policy = "Permission:appointments.complete")]
    public async Task<IActionResult> Complete(
        int id,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await medicalRecordService
                .CompleteByAppointmentAsync(
                    actor.Value,
                    id,
                    ct));
    }

    // ==================== STAFF CANCEL ====================

    [HttpPatch("{id:int}/cancel")]
    [Authorize(Policy = "Permission:appointments.cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.ChangeStatusAsync(
                id,
                actor.Value,
                "cancel",
                true));
    }

    // ==================== PATIENT CANCEL ====================

    [HttpPatch("patient/me/{id:int}/cancel")]
    [Authorize(Roles = "Patient")]
    public async Task<IActionResult> CancelMine(int id)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.ChangeStatusAsync(
                id,
                actor.Value,
                "cancel",
                false));
    }

    // ==================== BOOKABLE SERVICES ====================

    [HttpGet("bookable-services")]
    [Authorize(Roles = "Patient,Receptionist")]
    public async Task<IActionResult> GetBookableServices()
    {
        return ToActionResult(
            await service.GetBookableServicesAsync());
    }

    // =====================================================
    // ROOM HISTORY - NEW
    // =====================================================

    [HttpGet("{id:int}/room-history")]
    [Authorize(Roles = "Admin,Receptionist,Doctor,Patient")]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetRoomHistory(int id)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        var roles = new[]
        {
            "Admin",
            "Receptionist",
            "Doctor",
            "Patient"
        };

        var role = roles.FirstOrDefault(User.IsInRole);

        if (role is null)
            return Forbid();

        return ToActionResult(
            await service.GetRoomHistoryAsync(
                id,
                actor.Value,
                role));
    }

    // ==================== PENDING FOLLOW-UPS ====================

    [HttpGet("follow-ups/pending")]
    [Authorize(
        Roles = "Receptionist",
        Policy = "Permission:appointments.read")]
    public async Task<IActionResult> GetPendingFollowUps()
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetPendingFollowUpsAsync(
                actor.Value));
    }

    // ==================== PATIENT FOLLOW-UPS ====================

    [HttpGet("follow-ups/me")]
    [Authorize(Roles = "Patient")]
    public async Task<IActionResult> GetMyFollowUps()
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetMyFollowUpsAsync(
                actor.Value));
    }

    // ==================== FOLLOW-UP SLOTS ====================

    [HttpGet("follow-ups/{id:int}/available-slots")]
    [Authorize(Roles = "Receptionist,Patient")]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetFollowUpSlots(
        int id,
        [FromQuery] DateOnly? date)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetFollowUpSlotsAsync(
                id,
                actor.Value,
                IsReceptionist,
                date));
    }

    // ==================== FOLLOW-UP CONFIRM ====================

    [HttpPatch("follow-ups/{id:int}/confirm")]
    [Authorize(Roles = "Receptionist,Patient")]
    public async Task<IActionResult> ConfirmFollowUp(
        int id,
        [FromBody] ConfirmFollowUpDto dto)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.ConfirmFollowUpAsync(
                id,
                actor.Value,
                IsReceptionist,
                dto));
    }

    // ==================== FOLLOW-UP RESCHEDULE ====================

    [HttpPatch("follow-ups/{id:int}/reschedule")]
    [Authorize(Roles = "Receptionist,Patient")]
    public async Task<IActionResult> RescheduleFollowUp(
        int id,
        [FromBody] ConfirmFollowUpDto dto)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.RescheduleFollowUpAsync(
                id,
                actor.Value,
                IsReceptionist,
                dto));
    }

    // ==================== FOLLOW-UP CANCEL ====================

    [HttpPatch("follow-ups/{id:int}/cancel")]
    [Authorize(Roles = "Receptionist,Patient")]
    public async Task<IActionResult> CancelFollowUp(int id)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.CancelFollowUpAsync(
                id,
                actor.Value,
                IsReceptionist));
    }
}