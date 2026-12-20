using System.Security.Claims;
using Hospital.Application.Common;
using Hospital.Application.LabResults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/lab-results")]
[Authorize]
public sealed class LabResultsController(ILabResultService service) : ControllerBase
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

    // Technician nhập kết quả Draft
    [HttpPost("technician/create")]
    [Authorize(Policy = "Permission:labresults.create")]
    public async Task<IActionResult> Create([FromBody] CreateLabResultDto dto, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.CreateResultAsync(actor.Value, dto, ct));
    }

    // Technician sửa kết quả Draft
    [HttpPut("technician/{id:int}")]
    [Authorize(Policy = "Permission:labresults.update")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateLabResultDto dto, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.UpdateResultAsync(actor.Value, id, dto, ct));
    }

    // Technician xác nhận kết quả
    [HttpPatch("technician/{id:int}/confirm")]
    [Authorize(Policy = "Permission:labresults.confirm")]
    public async Task<IActionResult> Confirm(int id, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.ConfirmResultAsync(actor.Value, id, ct));
    }

    // Doctor được phân công hoặc Technician phụ trách
    [HttpGet("service-order/{serviceOrderId:int}")]
    [Authorize(Policy = "Permission:labresults.read")]
    public async Task<IActionResult> GetByServiceOrder(int serviceOrderId, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.GetResultByOrderAsync(actor.Value, serviceOrderId, ct));
    }

    // Doctor xem kết quả xét nghiệm được phân công
    [HttpGet("doctor/me")]
    [Authorize(Policy = "Permission:labresults.read")]
    public async Task<IActionResult> GetDoctorResults(CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.GetDoctorResultsAsync(actor.Value, ct));
    }

    // Patient xem kết quả của mình
    [HttpGet("patient/me")]
    [Authorize]
    public async Task<IActionResult> GetMyResults(CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.GetPatientResultsAsync(actor.Value, ct));
    }
}