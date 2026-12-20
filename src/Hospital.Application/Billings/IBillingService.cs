using Hospital.Application.Common;

namespace Hospital.Application.Billing;

public interface IBillingService
{
    Task<ApiResponse<InvoiceDto>> CreateInvoiceAsync(
        int receptionistUserId,
        CreateInvoiceDto dto,
        CancellationToken ct = default);

    Task<ApiResponse<InvoiceDto>> GetInvoiceAsync(
        int actorUserId,
        int invoiceId,
        CancellationToken ct = default);

    Task<ApiResponse<InvoiceDto>> GetByAppointmentAsync(
        int receptionistUserId,
        int appointmentId,
        CancellationToken ct = default);

    Task<ApiResponse<List<InvoiceDto>>> GetMyInvoicesAsync(
        int patientUserId,
        CancellationToken ct = default);

    Task<ApiResponse<CashPaymentResultDto>> PayCashAsync(
        int receptionistUserId,
        PayCashDto dto,
        CancellationToken ct = default);

    // Thanh toán chuyển khoản tại quầy.
    Task<ApiResponse<CashPaymentResultDto>> PayTransferAsync(
        int receptionistUserId,
        PayTransferDto dto,
        CancellationToken ct = default);

    Task<ApiResponse<List<PaymentDto>>> GetPaymentsAsync(
        int actorUserId,
        int invoiceId,
        CancellationToken ct = default);

    Task<ApiResponse<List<PendingInvoiceAppointmentDto>>>
        GetPendingInvoiceAppointmentsAsync(
            int receptionistUserId,
            CancellationToken ct = default);

    Task<ApiResponse<InvoiceDto>> PreviewInvoiceAsync(
        int receptionistUserId,
        int appointmentId,
        CancellationToken ct = default);

    Task<ApiResponse<List<PaymentDto>>> GetDailyPaymentsAsync(
        int actorUserId,
        DateTime date,
        CancellationToken ct = default);

    Task<ApiResponse<List<ReceptionistInvoiceDto>>>
        GetReceptionistInvoicesAsync(
            int receptionistUserId,
            CancellationToken ct = default);
}