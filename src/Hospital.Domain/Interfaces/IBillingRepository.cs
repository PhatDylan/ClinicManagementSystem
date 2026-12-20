using Hospital.Domain.Common;
using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;

public interface IBillingRepository
{
    Task<Appointment?> GetAppointmentForBillingAsync(
        int appointmentId,
        CancellationToken ct = default);

    Task<Invoice?> GetInvoiceAsync(
        int invoiceId,
        CancellationToken ct = default);

    Task<Invoice?> GetInvoiceByAppointmentAsync(
        int appointmentId,
        CancellationToken ct = default);

    Task<List<Invoice>> GetPatientInvoicesAsync(
        int patientUserId,
        CancellationToken ct = default);

    Task<bool> IsActiveReceptionistAsync(
        int userId,
        CancellationToken ct = default);

    Task<bool> CanReadInvoiceAsync(
        int userId,
        int invoiceId,
        CancellationToken ct = default);

    Task AddInvoiceAsync(
        Invoice invoice,
        CancellationToken ct = default);

    Task AddPaymentAsync(
        Payment payment,
        CancellationToken ct = default);

    Task SaveChangesAsync(
        CancellationToken ct = default);

    Task<List<PendingInvoiceAppointmentReadModel>>
        GetPendingInvoiceAppointmentsAsync(
            CancellationToken ct = default);

    Task<List<Payment>> GetDailyPaymentsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken ct = default);


    Task<List<ReceptionistInvoiceReadModel>>
        GetReceptionistInvoicesAsync(
            CancellationToken ct = default);

    Task<T> InTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default);
}