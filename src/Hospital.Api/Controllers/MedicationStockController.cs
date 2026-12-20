using System.Security.Claims;
using Hospital.Application.Common;
using Hospital.Application.MedicationStock;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/medication-stock")]
[Authorize(Roles = "Admin")]
public sealed class MedicationStockController(
    IMedicationStockService service) : ControllerBase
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
        var value = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var id)
            ? id
            : null;
    }

    // ==================== DOCUMENTS ====================

    [HttpGet("documents")]
    public async Task<IActionResult> GetDocuments(
        [FromQuery] int take = 50,
        CancellationToken ct = default)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetDocumentsAsync(
                actor.Value,
                take,
                ct));
    }

    // ==================== MEDICATION BATCHES ====================

    [HttpGet("batches/{medicationId:int}")]
    public async Task<IActionResult> GetBatches(
        int medicationId,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetBatchesAsync(
                actor.Value,
                medicationId,
                ct));
    }

    // ==================== ALERTS ====================

    [HttpGet("alerts")]
    public async Task<IActionResult> GetAlerts(
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetAlertsAsync(
                actor.Value,
                ct));
    }

    // ==================== IMPORT / EXPORT ====================

    [HttpPost("documents")]
    public async Task<IActionResult> Post(
        [FromBody] PostStockDocumentDto dto,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.PostAsync(
                actor.Value,
                dto,
                ct));
    }

    // ==================== UPDATE THRESHOLD ====================

    [HttpPatch("threshold/{medicationId:int}")]
    public async Task<IActionResult> UpdateThreshold(
        int medicationId,
        [FromBody] UpdateStockThresholdDto dto,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.UpdateThresholdAsync(
                actor.Value,
                medicationId,
                dto,
                ct));
    }
}