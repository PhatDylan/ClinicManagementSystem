using System.Security.Claims;
using Hospital.Application.Common;
using Hospital.Application.Pharmacy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/pharmacist-read")]
[Authorize(Roles = "Pharmacist")]
public sealed class PharmacistReadController(PharmacistReadService service) : ControllerBase
{
    private int? CurrentUserId()
    {
        var value = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var id)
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

    [HttpGet("inventory")]
    [Authorize(Policy = "Permission:medications.read")]
    public async Task<IActionResult> GetInventory(
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetInventoryAsync(
                actor.Value, ct));
    }

    [HttpGet("dispensed/{prescriptionId:int}")]
    [Authorize(Policy = "Permission:dispensations.create")]
    public async Task<IActionResult> GetDispensed(
        int prescriptionId,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetDispensedAsync(
                actor.Value,
                prescriptionId,
                ct));
    }
}