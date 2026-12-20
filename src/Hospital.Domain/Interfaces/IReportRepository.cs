using Hospital.Domain.Reports;

namespace Hospital.Domain.Interfaces;

public interface IReportRepository
{
    Task<List<AppointmentReportRow>> GetAppointmentsAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken ct = default);

    Task<List<InvoiceReportRow>> GetInvoicesAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken ct = default);

    Task<List<PaymentReportRow>> GetPaymentsAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken ct = default);

    Task<List<ServiceUsageRow>> GetServiceUsageAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken ct = default);

    Task<List<MedicationStockRow>> GetMedicationStocksAsync(
        CancellationToken ct = default);

    Task<List<AppointmentActivityRow>> GetAppointmentActivityAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken ct = default);

    Task<List<DoctorActivityRow>> GetDoctorsForReportAsync(
        CancellationToken ct = default);
}