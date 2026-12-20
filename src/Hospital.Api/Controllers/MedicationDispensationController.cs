using System.Security.Claims;
using Hospital.Application.Common;
using Hospital.Application.Pharmacy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class MedicationDispensationsController(IPharmacyService service) : ControllerBase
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

    // Pharmacist cấp phát toàn bộ đơn thuốc
    [HttpPost("pharmacist/prescription/{prescriptionId:int}")]
    [Authorize(Policy = "Permission:dispensations.create")]
    public async Task<IActionResult> Dispense(int prescriptionId, [FromBody] DispensePrescriptionDto dto, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.DispensePrescriptionAsync(actor.Value, prescriptionId, dto, ct));
    }


    [HttpGet("pharmacist/prescription/{prescriptionId:int}/preparation")]
    [Authorize(Policy = "Permission:dispensations.create")]
    public async Task<IActionResult> GetPreparation(int prescriptionId, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.GetPreparationAsync(actor.Value, prescriptionId, ct));
    }


    [HttpPut("pharmacist/prescription/{prescriptionId:int}/preparation")]
    [Authorize(Policy = "Permission:dispensations.create")]
    public async Task<IActionResult> SavePreparation(int prescriptionId, [FromBody] SavePrescriptionPreparationDto dto, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.SavePreparationAsync(actor.Value, prescriptionId, dto, ct));
    }

}