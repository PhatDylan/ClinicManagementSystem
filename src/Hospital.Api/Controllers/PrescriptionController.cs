using System.Security.Claims;
using Hospital.Application.Common;
using Hospital.Application.Pharmacy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class PrescriptionsController(IPharmacyService service) : ControllerBase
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

    // Doctor tạo đơn thuốc Draft
    [HttpPost("doctor/create")]
    [Authorize(Policy = "Permission:prescriptions.create")]
    public async Task<IActionResult> Create([FromBody] CreatePrescriptionDto dto, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.CreatePrescriptionAsync(actor.Value, dto, ct));
    }

    // Doctor xác nhận đơn thuốc
    [HttpPatch("doctor/{id:int}/confirm")]
    [Authorize(Policy = "Permission:prescriptions.confirm")]
    public async Task<IActionResult> Confirm(int id, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.ConfirmPrescriptionAsync(actor.Value, id, ct));
    }

    // Patient xem đơn thuốc của mình
    [HttpGet("patient/me")]
    [Authorize(Policy = "Permission:prescriptions.read")]
    public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.GetMyPrescriptionsAsync(actor.Value, ct));
    }

    // Pharmacist xem đơn đã xác nhận, chờ cấp phát
    [HttpGet("pharmacy/pending")]
    [Authorize(Policy = "Permission:prescriptions.read")]
    public async Task<IActionResult> GetPending(CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.GetPendingPrescriptionsAsync(actor.Value, ct));
    }

    // Xem chi tiết đơn theo quyền Doctor/Pharmacist/Patient
    [HttpGet("{id:int}")]
    [Authorize(Policy = "Permission:prescriptions.read")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.GetPrescriptionAsync(actor.Value, id, ct));
    }


    [HttpPatch("doctor/{id:int}/cancel")]
    [Authorize(Policy = "Permission:prescriptions.update")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.CancelPrescriptionAsync(actor.Value, id, ct));
    }

}