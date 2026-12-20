using Hospital.Application.Common;
using Hospital.Application.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ReportsController(IReportService service) : ControllerBase
{
    private ObjectResult ToActionResult<T>(ApiResponse<T> response)
    {
        return StatusCode(response.StatusCode, response);
    }

    // 1. Dashboard tổng hợp
    [HttpGet("dashboard")]
    [Authorize(Policy = "Permission:reports.appointments")]
    [Authorize(Policy = "Permission:reports.revenue")]
    [Authorize(Policy = "Permission:reports.medications")]
    public async Task<IActionResult> GetDashboard([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] int lowStockThreshold = 10, CancellationToken ct = default)
    {
        return ToActionResult(await service.GetDashboardAsync(from, to, lowStockThreshold, ct));
    }

    // Báo cáo lượt khám
    [HttpGet("appointments")]
    [Authorize(Policy = "Permission:reports.appointments")]
    public async Task<IActionResult> GetAppointments([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        return ToActionResult(await service.GetAppointmentReportAsync(from, to, ct));
    }

    // Báo cáo doanh thu
    [HttpGet("revenue")]
    [Authorize(Policy = "Permission:reports.revenue")]
    public async Task<IActionResult> GetRevenue([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        return ToActionResult(await service.GetRevenueReportAsync(from, to, ct));
    }

    // Báo cáo tồn kho thuốc
    [HttpGet("medications")]
    [Authorize(Policy = "Permission:reports.medications")]
    public async Task<IActionResult> GetMedications([FromQuery] int lowStockThreshold = 10, CancellationToken ct = default)
    {
        return ToActionResult(await service.GetMedicationReportAsync(lowStockThreshold, ct));
    }
}