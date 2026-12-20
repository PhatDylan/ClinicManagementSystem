using System.Security.Claims;
using Hospital.Application.Common;
using Hospital.Application.Billing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class PaymentsController(IBillingService service) : ControllerBase
{
    private ObjectResult ToActionResult<T>(ApiResponse<T> response)
    {
        return StatusCode(response.StatusCode, response);
    }

    private int? CurrentUserId()
    {
        var value = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var id)
            ? id
            : null;
    }

    // ==================== CASH ====================

    [HttpPost("receptionist/cash")]
    [Authorize(
        Roles = "Receptionist",
        Policy = "Permission:payments.collect_cash")]
    public async Task<IActionResult> PayCash(
        [FromBody] PayCashDto dto,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.PayCashAsync(
                actor.Value, dto, ct));
    }

    // ==================== BANK TRANSFER ====================

    [HttpPost("receptionist/transfer")]
    [Authorize(Roles = "Receptionist", Policy = "Permission:payments.collect_cash")]
    public async Task<IActionResult> PayTransfer(
        [FromBody] PayTransferDto dto,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.PayTransferAsync(
                actor.Value, dto, ct));
    }

    // ==================== PAYMENT HISTORY ====================

    [HttpGet("invoice/{invoiceId:int}")]
    [Authorize(Policy = "Permission:payments.read")]
    public async Task<IActionResult> GetByInvoice(
        int invoiceId,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetPaymentsAsync(
                actor.Value, invoiceId, ct));
    }

    // ==================== DAILY PAYMENTS ====================

    [HttpGet("receptionist/daily")]
    [Authorize(
        Roles = "Receptionist",
        Policy = "Permission:payments.read")]
    public async Task<IActionResult> GetDailyPayments(
        [FromQuery] DateTime date,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await service.GetDailyPaymentsAsync(
                actor.Value, date, ct));
    }
}