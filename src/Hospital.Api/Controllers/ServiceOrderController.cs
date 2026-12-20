using System.Security.Claims;
using Hospital.Application.Common;
using Hospital.Application.LabResults;
using Hospital.Application.LabResults;
using Hospital.Application.ServiceOrders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ServiceOrdersController(IServiceOrderService service) : ControllerBase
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

    // Doctor tạo chỉ định xét nghiệm
    [HttpPost]
    [Authorize(Policy = "Permission:serviceorders.create")]
    public async Task<IActionResult> Create([FromBody] CreateServiceOrderDto dto, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.CreateOrderAsync(actor.Value, dto, ct));
    }

    // Doctor xem chỉ định của MedicalRecord được phân công
    [HttpGet("medical-record/{medicalRecordId:int}")]
    [Authorize(Policy = "Permission:serviceorders.read")]
    public async Task<IActionResult> GetByMedicalRecord(int medicalRecordId, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.GetOrdersByMedicalRecordAsync(actor.Value, medicalRecordId, ct));
    }

    // Technician xem chỉ định chờ xét nghiệm
    [HttpGet("technician/pending")]
    [Authorize(Policy = "Permission:serviceorders.read")]
    public async Task<IActionResult> GetPending(CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.GetPendingOrdersAsync(actor.Value, ct));
    }


    // Doctor xác nhận dịch vụ không yêu cầu LabResult
    // đã được thực hiện.
    [HttpPatch("{id:int}/complete-non-lab")]
    [Authorize(Roles = "Doctor")]
    [Authorize(Policy = "Permission:serviceorders.create")]
    public async Task<IActionResult> CompleteNonLab(int id, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.CompleteNonLabAsync(actor.Value, id, ct));
    }


    [HttpPatch("{id:int}/cancel")]
    [Authorize(Roles = "Doctor")]
    [Authorize(Policy = "Permission:serviceorders.create")]
    public async Task<IActionResult> CancelOrder(int id, CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(await service.CancelOrderAsync(actor.Value, id, ct));
    }


    // Dashboard kỹ thuật viên.
    [HttpGet("technician/dashboard")]
    [Authorize(Roles = "Technician")]
    [Authorize(Policy = "Permission:serviceorders.read")]
    public async Task<IActionResult> GetTechnicianDashboard(CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        var response =
            await service.GetTechnicianDashboardAsync(
                actor.Value, ct);

        return ToActionResult(response);
    }



}