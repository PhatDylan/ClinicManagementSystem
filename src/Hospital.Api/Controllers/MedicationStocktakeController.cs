using System.Security.Claims;
using Hospital.Application.MedicationStock;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/medication-stocktakes")]
[Authorize(Roles = "Admin")]
public sealed class MedicationStocktakeController(IMedicationStockService service) : ControllerBase
{
    private int AdminUserId =>
        int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var id)
                ? id
                : 0;


    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateMedicationStocktakeDto dto,
        CancellationToken ct)
    {
        var result = await service.CreateStocktakeAsync(
            AdminUserId, dto, ct);

        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("verify")]
    public async Task<IActionResult> VerifyUnverifiedBatch(
        [FromBody] VerifyUnverifiedMedicationBatchDto dto,
        CancellationToken ct)
    {
        var result = await service.VerifyUnverifiedBatchAsync(
            AdminUserId, dto, ct);

        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("medication/{medicationId:int}")]
    public async Task<IActionResult> GetByMedication(
        int medicationId,
        CancellationToken ct)
    {
        var result = await service.GetStocktakesAsync(
            AdminUserId, medicationId, ct);

        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("{stocktakeId:int}")]
    public async Task<IActionResult> GetById(
        int stocktakeId,
        CancellationToken ct)
    {
        var result = await service.GetStocktakeByIdAsync(
            AdminUserId, stocktakeId, ct);

        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("{stocktakeId:int}/allocations")]
    public async Task<IActionResult> Allocate(
        int stocktakeId,
        [FromBody] AllocateMedicationStocktakeDto dto,
        CancellationToken ct)
    {
        var result = await service.AllocateStocktakeAsync(
            AdminUserId, stocktakeId, dto, ct);

        return StatusCode(result.StatusCode, result);
    }
}