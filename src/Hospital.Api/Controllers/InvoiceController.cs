using System.Security.Claims;
using Hospital.Application.Common;
using Hospital.Application.Billing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class InvoicesController(IBillingService service) : ControllerBase
{
    private ObjectResult ToActionResult<T>(
        ApiResponse<T> response)
    {
        return StatusCode(response.StatusCode, response);
    }

    private int? CurrentUserId()
    {
        var value = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var id) && id > 0

            ? id

            : null;
    }

    // =====================================================
    // CREATE
    // =====================================================

    [HttpPost]
    [Authorize(Policy = "Permission:invoices.create")]
    public async Task<IActionResult> Create(
        [FromBody] CreateInvoiceDto dto,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.CreateInvoiceAsync(
                actor.Value, dto, ct));
    }

    // =====================================================
    // GET BY ID
    // =====================================================

    [HttpGet("{id:int}")]
    [Authorize(Policy = "Permission:invoices.read")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetInvoiceAsync(
                actor.Value, id, ct));
    }

    // =====================================================
    // GET BY APPOINTMENT
    // =====================================================

    [HttpGet("appointment/{appointmentId:int}")]
    [Authorize(Policy = "Permission:invoices.read")]
    public async Task<IActionResult> GetByAppointment(
        int appointmentId,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetByAppointmentAsync(
                actor.Value, appointmentId, ct));
    }

    // =====================================================
    // PATIENT: MY INVOICES
    // =====================================================

    [HttpGet("patient/me")]
    [Authorize]
    public async Task<IActionResult> GetMine(
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetMyInvoicesAsync(
                actor.Value, ct));
    }

    // =====================================================
    // RECEPTIONIST: PENDING APPOINTMENTS
    // =====================================================

    [HttpGet("receptionist/pending-appointments")]
    [Authorize(Policy = "Permission:invoices.read")]
    public async Task<IActionResult> GetPendingAppointments(
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetPendingInvoiceAppointmentsAsync(
                actor.Value, ct));
    }

    // =====================================================
    // RECEPTIONIST: PREVIEW
    // =====================================================

    [HttpGet("receptionist/preview/{appointmentId:int}")]
    [Authorize(Policy = "Permission:invoices.read")]
    public async Task<IActionResult> Preview(
        int appointmentId,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.PreviewInvoiceAsync(
                actor.Value, appointmentId, ct));
    }

    // =====================================================
    // NEW: RECEPTIONIST INVOICE LIST
    // =====================================================

    [HttpGet("receptionist/list")]
    [Authorize(Roles = "Receptionist",
        Policy = "Permission:invoices.read")]
    public async Task<IActionResult> GetReceptionistInvoices(
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetReceptionistInvoicesAsync(
                actor.Value, ct));
    }
}