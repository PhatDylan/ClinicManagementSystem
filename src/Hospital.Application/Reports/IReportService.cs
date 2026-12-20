using Hospital.Application.Common;

namespace Hospital.Application.Reports;

public interface IReportService
{
    Task<ApiResponse<AppointmentReportDto>> GetAppointmentReportAsync(DateOnly? from, DateOnly? to, CancellationToken ct = default);

    Task<ApiResponse<RevenueReportDto>> GetRevenueReportAsync(DateOnly? from, DateOnly? to, CancellationToken ct = default);

    Task<ApiResponse<MedicationReportDto>> GetMedicationReportAsync(int lowStockThreshold, CancellationToken ct = default);

    Task<ApiResponse<DashboardDto>> GetDashboardAsync(DateOnly? from, DateOnly? to, int lowStockThreshold, CancellationToken ct = default);
}