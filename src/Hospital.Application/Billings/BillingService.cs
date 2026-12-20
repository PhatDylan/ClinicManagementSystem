using Hospital.Application.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Microsoft.Extensions.Options;

namespace Hospital.Application.Billing;

public sealed class BillingService(IBillingRepository repo, IOptions<BillingOptions> billingOptions) : IBillingService
{
    private const decimal MaxMoney = 9999999999999999.99m;

    // ==================== HELPERS ====================

    private static DateTime Utc(DateTime value)
        => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static bool IsValidMoney(decimal amount)
        => amount >= 0m &&
           amount <= MaxMoney &&
           decimal.Round(amount, 2) == amount;

    private static bool IsFollowUp(Appointment appointment)
        => appointment.PreviousMedicalRecordId.HasValue;

    private static bool IsFreeFollowUp(Appointment appointment)
        => IsFollowUp(appointment) &&
           appointment.IsFreeFollowUp;

    // ==================== MAP INVOICE ====================

    private static InvoiceDto Map(
        Invoice invoice,
        Appointment? sourceAppointment = null)
    {
        var paid = invoice.Payments.Sum(p => p.Amount);

        var appointment =
            sourceAppointment ?? invoice.Appointment;

        return new InvoiceDto
        {
            Id = invoice.Id,
            AppointmentId = invoice.AppointmentId,
            TotalAmount = invoice.TotalAmount,
            PaidAmount = paid,

            RemainingAmount = Math.Max(
                0m, invoice.TotalAmount - paid),

            Status = invoice.Status,
            CreatedAt = Utc(invoice.CreatedAt),

            PreviousMedicalRecordId =
                appointment?.PreviousMedicalRecordId,

            IsFreeFollowUp =
                appointment is not null &&
                IsFreeFollowUp(appointment),

            Details = invoice.Details
                .OrderBy(d => d.ItemType)
                .ThenBy(d => d.Id)
                .Select(d => new InvoiceDetailDto
                {
                    Id = d.Id,
                    ItemType = d.ItemType,
                    ReferenceId = d.ReferenceId,
                    Description = d.Description,
                    Quantity = d.Quantity,
                    UnitPrice = d.UnitPrice,
                    LineTotal = d.LineTotal
                })
                .ToList()
        };
    }

    // ==================== MAP PAYMENT ====================

    private static PaymentDto Map(Payment payment) => new()
    {
        Id = payment.Id,
        InvoiceId = payment.InvoiceId,
        CollectedByUserId = payment.CollectedByUserId,
        Method = payment.Method,
        Amount = payment.Amount,
        CashReceived = payment.CashReceived,
        ChangeGiven = payment.ChangeGiven,
        PaidAt = Utc(payment.PaidAt),
        Notes = payment.Notes
    };

    // ==================== RECEPTIONIST INVOICES ====================

    public async Task<ApiResponse<List<ReceptionistInvoiceDto>>>
        GetReceptionistInvoicesAsync(
            int receptionistUserId,
            CancellationToken ct = default)
    {
        if (!await repo.IsActiveReceptionistAsync(
            receptionistUserId, ct))
        {
            return ApiResponse<List<ReceptionistInvoiceDto>>.Fail(
                "Bạn không có quyền xem danh sách hóa đơn.", 403);
        }

        var invoices =
            await repo.GetReceptionistInvoicesAsync(ct);

        var result = invoices.Select(x =>
            new ReceptionistInvoiceDto
            {
                Id = x.Id,
                AppointmentId = x.AppointmentId,
                PatientName = x.PatientName,
                PatientPhone = x.PatientPhone,
                TotalAmount = x.TotalAmount,
                PaidAmount = x.PaidAmount,

                RemainingAmount = Math.Max(
                    0m, x.TotalAmount - x.PaidAmount),

                Status = x.Status,
                CreatedAt = Utc(x.CreatedAt)
            })
            .ToList();

        return ApiResponse<List<ReceptionistInvoiceDto>>.Ok(
            result, "Lấy danh sách hóa đơn thành công.");
    }

    // ==================== CREATE INVOICE ====================

    public async Task<ApiResponse<InvoiceDto>> CreateInvoiceAsync(
        int receptionistUserId,
        CreateInvoiceDto dto,
        CancellationToken ct = default)
    {
        if (dto is null || dto.AppointmentId <= 0)
        {
            return ApiResponse<InvoiceDto>.Fail(
                "Mã lịch khám không hợp lệ.", 400);
        }

        return await repo.InTransactionAsync(async token =>
        {
            if (!await repo.IsActiveReceptionistAsync(
                receptionistUserId, token))
            {
                return ApiResponse<InvoiceDto>.Fail(
                    "Tài khoản Receptionist không hợp lệ.", 403);
            }

            if (await repo.GetInvoiceByAppointmentAsync(
                dto.AppointmentId, token) is not null)
            {
                return ApiResponse<InvoiceDto>.Fail(
                    "Lịch khám đã có hóa đơn.", 409);
            }

            var appointment =
                await repo.GetAppointmentForBillingAsync(
                    dto.AppointmentId, token);

            if (appointment is null)
            {
                return ApiResponse<InvoiceDto>.Fail(
                    "Không tìm thấy lịch khám.", 404);
            }

            var draft = BuildInvoiceDraft(
                appointment, billingOptions.Value);

            if (draft.Invoice is null)
            {
                return ApiResponse<InvoiceDto>.Fail(
                    draft.Error ?? "Không thể lập hóa đơn.",
                    draft.StatusCode);
            }

            var invoice = draft.Invoice;

            await repo.AddInvoiceAsync(invoice, token);

            await repo.SaveChangesAsync(token);

            var message = invoice.TotalAmount == 0m
                ? "Tạo hóa đơn thành công. Không phát sinh khoản thu."
                : "Tạo hóa đơn thành công.";

            return ApiResponse<InvoiceDto>.Ok(
                Map(invoice, appointment), message);

        }, ct);
    }

    // ==================== PREVIEW INVOICE ====================

    public async Task<ApiResponse<InvoiceDto>> PreviewInvoiceAsync(
        int receptionistUserId,
        int appointmentId,
        CancellationToken ct = default)
    {
        if (!await repo.IsActiveReceptionistAsync(
            receptionistUserId, ct))
        {
            return ApiResponse<InvoiceDto>.Fail(
                "Bạn không có quyền xem trước hóa đơn.", 403);
        }

        if (appointmentId <= 0)
        {
            return ApiResponse<InvoiceDto>.Fail(
                "Mã lịch khám không hợp lệ.", 400);
        }

        if (await repo.GetInvoiceByAppointmentAsync(
            appointmentId, ct) is not null)
        {
            return ApiResponse<InvoiceDto>.Fail(
                "Lịch khám đã có hóa đơn. Vui lòng tra cứu hóa đơn.",
                409);
        }

        var appointment =
            await repo.GetAppointmentForBillingAsync(
                appointmentId, ct);

        if (appointment is null)
        {
            return ApiResponse<InvoiceDto>.Fail(
                "Không tìm thấy lịch khám.", 404);
        }

        var draft = BuildInvoiceDraft(
            appointment, billingOptions.Value);

        if (draft.Invoice is null)
        {
            return ApiResponse<InvoiceDto>.Fail(
                draft.Error ?? "Không thể xem trước hóa đơn.",
                draft.StatusCode);
        }

        var preview = Map(draft.Invoice, appointment);

        preview.Id = 0;
        preview.PaidAmount = 0m;
        preview.RemainingAmount = preview.TotalAmount;

        preview.Status = preview.TotalAmount == 0m
            ? InvoiceStatus.Paid
            : InvoiceStatus.Unpaid;

        return ApiResponse<InvoiceDto>.Ok(
            preview, "Xem trước chi phí thành công.");
    }

    // ==================== GET INVOICE ====================

    public async Task<ApiResponse<InvoiceDto>> GetInvoiceAsync(
        int actorUserId,
        int invoiceId,
        CancellationToken ct = default)
    {
        if (!await repo.CanReadInvoiceAsync(
            actorUserId, invoiceId, ct))
        {
            return ApiResponse<InvoiceDto>.Fail(
                "Không tìm thấy hóa đơn trong phạm vi truy cập.",
                404);
        }

        var invoice = await repo.GetInvoiceAsync(invoiceId, ct);

        if (invoice is null)
        {
            return ApiResponse<InvoiceDto>.Fail(
                "Không tìm thấy hóa đơn.", 404);
        }

        return ApiResponse<InvoiceDto>.Ok(Map(invoice));
    }

    public async Task<ApiResponse<InvoiceDto>> GetByAppointmentAsync(
        int receptionistUserId,
        int appointmentId,
        CancellationToken ct = default)
    {
        if (!await repo.IsActiveReceptionistAsync(
            receptionistUserId, ct))
        {
            return ApiResponse<InvoiceDto>.Fail(
                "Bạn không có quyền tra cứu hóa đơn.", 403);
        }

        var invoice =
            await repo.GetInvoiceByAppointmentAsync(
                appointmentId, ct);

        if (invoice is null)
        {
            return ApiResponse<InvoiceDto>.Fail(
                "Không tìm thấy hóa đơn.", 404);
        }

        return ApiResponse<InvoiceDto>.Ok(Map(invoice));
    }

    // ==================== PATIENT INVOICES ====================

    public async Task<ApiResponse<List<InvoiceDto>>> GetMyInvoicesAsync(
        int patientUserId,
        CancellationToken ct = default)
    {
        var invoices =
            await repo.GetPatientInvoicesAsync(patientUserId, ct);

        return ApiResponse<List<InvoiceDto>>.Ok(
            invoices.Select(x => Map(x)).ToList(),
            "Lấy danh sách hóa đơn thành công.");
    }

    // ==================== CASH PAYMENT ====================

    public async Task<ApiResponse<CashPaymentResultDto>> PayCashAsync(
        int receptionistUserId,
        PayCashDto dto,
        CancellationToken ct = default)
    {
        if (dto is null || dto.InvoiceId <= 0)
        {
            return ApiResponse<CashPaymentResultDto>.Fail(
                "Thông tin thanh toán không hợp lệ.", 400);
        }

        return await CollectPaymentAsync(
            receptionistUserId,
            dto.InvoiceId,
            PaymentMethod.Cash,
            dto.Amount,
            dto.CashReceived,
            dto.Notes,
            settleFull: false,
            ct: ct);
    }

    // ==================== BANK TRANSFER ====================

    public async Task<ApiResponse<CashPaymentResultDto>>
        PayTransferAsync(
            int receptionistUserId,
            PayTransferDto dto,
            CancellationToken ct = default)
    {
        if (dto is null || dto.InvoiceId <= 0)
        {
            return ApiResponse<CashPaymentResultDto>.Fail(
                "Thông tin chuyển khoản không hợp lệ.", 400);
        }

        if (!dto.VerifiedReceived)
        {
            return ApiResponse<CashPaymentResultDto>.Fail(
                "Cần xác nhận tiền đã vào tài khoản phòng khám.",
                400);
        }

        if (string.IsNullOrWhiteSpace(dto.Reference) ||
            dto.Reference.Trim().Length > 100)
        {
            return ApiResponse<CashPaymentResultDto>.Fail(
                "Mã giao dịch chuyển khoản không hợp lệ.", 400);
        }

        if (dto.Notes?.Length > 350)
        {
            return ApiResponse<CashPaymentResultDto>.Fail(
                "Ghi chú tối đa 350 ký tự.", 400);
        }

        var notes =
            $"Chuyển khoản - Mã GD: {dto.Reference.Trim()}";

        if (!string.IsNullOrWhiteSpace(dto.Notes))
        {
            notes += $" | {dto.Notes.Trim()}";
        }

        return await CollectPaymentAsync(
            receptionistUserId,
            dto.InvoiceId,
            PaymentMethod.Online,
            dto.Amount,
            0m,
            notes,
            settleFull: true,
            ct: ct);
    }

    // ==================== COMMON PAYMENT TRANSACTION ====================

    private async Task<ApiResponse<CashPaymentResultDto>>
        CollectPaymentAsync(
            int receptionistUserId,
            int invoiceId,
            PaymentMethod method,
            decimal amount,
            decimal cashReceived,
            string? notes,
            bool settleFull,
            CancellationToken ct)
    {
        if (invoiceId <= 0 ||
            amount <= 0m ||
            !IsValidMoney(amount) ||
            !IsValidMoney(cashReceived))
        {
            return ApiResponse<CashPaymentResultDto>.Fail(
                "Số tiền thanh toán không hợp lệ.", 400);
        }

        if (notes?.Length > 500)
        {
            return ApiResponse<CashPaymentResultDto>.Fail(
                "Ghi chú tối đa 500 ký tự.", 400);
        }

        if (method != PaymentMethod.Cash &&
            method != PaymentMethod.Online)
        {
            return ApiResponse<CashPaymentResultDto>.Fail(
                "Phương thức thanh toán không hợp lệ.", 400);
        }

        if (method == PaymentMethod.Cash &&
            cashReceived < amount)
        {
            return ApiResponse<CashPaymentResultDto>.Fail(
                "Tiền khách đưa không đủ.", 400);
        }

        return await repo.InTransactionAsync(async token =>
        {
            if (!await repo.IsActiveReceptionistAsync(
                receptionistUserId, token))
            {
                return ApiResponse<CashPaymentResultDto>.Fail(
                    "Tài khoản Receptionist không hợp lệ.", 403);
            }

            var invoice =
                await repo.GetInvoiceAsync(invoiceId, token);

            if (invoice is null)
            {
                return ApiResponse<CashPaymentResultDto>.Fail(
                    "Không tìm thấy hóa đơn.", 404);
            }

            if (invoice.TotalAmount == 0m)
            {
                return ApiResponse<CashPaymentResultDto>.Fail(
                    "Hóa đơn không phát sinh khoản thu.", 409);
            }

            if (invoice.Status != InvoiceStatus.Unpaid &&
                invoice.Status != InvoiceStatus.PartiallyPaid)
            {
                return ApiResponse<CashPaymentResultDto>.Fail(
                    "Hóa đơn đã thanh toán hoặc bị hủy.", 409);
            }

            var paid = invoice.Payments.Sum(p => p.Amount);

            var remaining = invoice.TotalAmount - paid;

            if (remaining <= 0m)
            {
                return ApiResponse<CashPaymentResultDto>.Fail(
                    "Hóa đơn không còn số tiền phải thu.", 409);
            }

            if (amount > remaining)
            {
                return ApiResponse<CashPaymentResultDto>.Fail(
                    "Số tiền thanh toán vượt số tiền còn nợ.", 400);
            }

            if (settleFull && amount != remaining)
            {
                return ApiResponse<CashPaymentResultDto>.Fail(
                    "Số dư hóa đơn đã thay đổi. Vui lòng kiểm tra lại.",
                    409);
            }

            var payment = new Payment
            {
                InvoiceId = invoice.Id,
                CollectedByUserId = receptionistUserId,
                Method = method,
                Amount = amount,

                CashReceived = method == PaymentMethod.Cash
                    ? cashReceived
                    : 0m,

                ChangeGiven = method == PaymentMethod.Cash
                    ? cashReceived - amount
                    : 0m,

                PaidAt = DateTime.UtcNow,

                Notes = string.IsNullOrWhiteSpace(notes)
                    ? null
                    : notes.Trim()
            };

            await repo.AddPaymentAsync(payment, token);

            var totalPaid = paid + payment.Amount;

            invoice.Status = totalPaid == invoice.TotalAmount
                ? InvoiceStatus.Paid
                : InvoiceStatus.PartiallyPaid;

            await repo.SaveChangesAsync(token);

            var updatedInvoice = Map(invoice);

            updatedInvoice.PaidAmount = totalPaid;

            updatedInvoice.RemainingAmount = Math.Max(
                0m, invoice.TotalAmount - totalPaid);

            var methodName = method == PaymentMethod.Cash
                ? "tiền mặt"
                : "chuyển khoản";

            var message = invoice.Status == InvoiceStatus.Paid
                ? $"Thanh toán {methodName} thành công."
                : "Thanh toán một phần thành công.";

            return ApiResponse<CashPaymentResultDto>.Ok(
                new CashPaymentResultDto
                {
                    Payment = Map(payment),
                    Invoice = updatedInvoice
                },
                message);

        }, ct);
    }

    // ==================== PAYMENT HISTORY ====================

    public async Task<ApiResponse<List<PaymentDto>>> GetPaymentsAsync(
        int actorUserId,
        int invoiceId,
        CancellationToken ct = default)
    {
        if (!await repo.CanReadInvoiceAsync(
            actorUserId, invoiceId, ct))
        {
            return ApiResponse<List<PaymentDto>>.Fail(
                "Không tìm thấy hóa đơn trong phạm vi truy cập.",
                404);
        }

        var invoice = await repo.GetInvoiceAsync(invoiceId, ct);

        if (invoice is null)
        {
            return ApiResponse<List<PaymentDto>>.Fail(
                "Không tìm thấy hóa đơn.", 404);
        }

        return ApiResponse<List<PaymentDto>>.Ok(
            invoice.Payments
                .OrderByDescending(p => p.PaidAt)
                .ThenByDescending(p => p.Id)
                .Select(Map)
                .ToList());
    }

    // ==================== PENDING INVOICES ====================

    public async Task<ApiResponse<List<PendingInvoiceAppointmentDto>>>
        GetPendingInvoiceAppointmentsAsync(
            int receptionistUserId,
            CancellationToken ct = default)
    {
        if (!await repo.IsActiveReceptionistAsync(
            receptionistUserId, ct))
        {
            return ApiResponse<List<PendingInvoiceAppointmentDto>>
                .Fail(
                    "Bạn không có quyền xem lịch khám chờ lập hóa đơn.",
                    403);
        }

        var appointments =
            await repo.GetPendingInvoiceAppointmentsAsync(ct);

        var result = appointments.Select(x =>
            new PendingInvoiceAppointmentDto
            {
                AppointmentId = x.AppointmentId,
                PatientName = x.PatientName,
                PatientPhone = x.PatientPhone,
                CompletedAt = x.CompletedAt,
                ServiceNames = x.ServiceNames.ToList()
            })
            .ToList();

        return ApiResponse<List<PendingInvoiceAppointmentDto>>.Ok(
            result,
            "Lấy danh sách lịch khám chờ lập hóa đơn thành công.");
    }

    // ==================== DAILY PAYMENTS ====================

    public async Task<ApiResponse<List<PaymentDto>>>
        GetDailyPaymentsAsync(
            int actorUserId,
            DateTime date,
            CancellationToken ct = default)
    {
        if (!await repo.IsActiveReceptionistAsync(actorUserId, ct))
        {
            return ApiResponse<List<PaymentDto>>.Fail(
                "Tài khoản lễ tân không hợp lệ hoặc không có quyền.",
                403);
        }

        var localStart = DateTime.SpecifyKind(
            date.Date, DateTimeKind.Unspecified);

        var fromUtc = Utc(localStart.AddHours(-7));

        var toUtc = fromUtc.AddDays(1);

        var payments = await repo.GetDailyPaymentsAsync(
            fromUtc, toUtc, ct);

        return ApiResponse<List<PaymentDto>>.Ok(
            payments.Select(Map).ToList(),
            "Lấy lịch sử giao dịch trong ngày thành công.");
    }

    // ==================== BUILD INVOICE ====================

    private static (
        Invoice? Invoice,
        string? Error,
        int StatusCode
    ) BuildInvoiceDraft(
        Appointment appointment,
        BillingOptions options)
    {
        if (appointment.Status != AppointmentStatus.Completed ||
            appointment.MedicalRecord is null ||
            appointment.MedicalRecord.Status !=
                MedicalRecordStatus.Completed)
        {
            return (null, "Hồ sơ khám chưa hoàn tất.", 409);
        }

        var record = appointment.MedicalRecord;

        var isFollowUp = IsFollowUp(appointment);

        var isFreeFollowUp = IsFreeFollowUp(appointment);

        if (isFollowUp &&
            (!appointment.FollowUpConfirmedAt.HasValue ||
             !appointment.CheckedInAt.HasValue))
        {
            return (
                null,
                "Lịch tái khám chưa xác nhận hoặc chưa check-in.",
                409);
        }

        // ==================== CONSULTATION FEE ====================

        decimal consultationFee;

        string consultationDescription;

        if (isFreeFollowUp)
        {
            consultationFee = 0m;

            consultationDescription = "Phí tái khám (miễn phí)";
        }
        else
        {
            var configuredFee = isFollowUp
                ? options.FollowUpConsultationFee
                    ?? options.ConsultationFee
                : options.ConsultationFee;

            if (!configuredFee.HasValue ||
                !IsValidMoney(configuredFee.Value))
            {
                return (
                    null,
                    isFollowUp
                        ? "Chưa cấu hình phí tái khám hợp lệ."
                        : "Chưa cấu hình Billing:ConsultationFee.",
                    409);
            }

            consultationFee = configuredFee.Value;

            consultationDescription = isFollowUp
                ? "Phí tái khám"
                : "Phí khám bệnh";
        }

        var invoice = new Invoice
        {
            AppointmentId = appointment.Id,
            Status = InvoiceStatus.Unpaid,
            CreatedAt = DateTime.UtcNow
        };

        invoice.Details.Add(new InvoiceDetail
        {
            ItemType = InvoiceItemType.Consultation,
            ReferenceId = appointment.Id,
            Description = consultationDescription,
            Quantity = 1,
            UnitPrice = consultationFee,
            LineTotal = consultationFee
        });

        // ==================== SERVICES ====================

        foreach (var order in record.ServiceOrders)
        {
            if (order.Status == ServiceOrderStatus.Cancelled)
                continue;

            if (order.Status != ServiceOrderStatus.Completed)
            {
                return (
                    null,
                    "Còn dịch vụ chưa hoàn thành.",
                    409);
            }

            if (!IsValidMoney(order.UnitPrice))
            {
                return (
                    null,
                    $"Đơn giá dịch vụ #{order.Id} không hợp lệ.",
                    409);
            }

            invoice.Details.Add(new InvoiceDetail
            {
                ItemType = InvoiceItemType.Service,
                ReferenceId = order.Id,
                Description = order.Service.Name,
                Quantity = 1,
                UnitPrice = order.UnitPrice,
                LineTotal = order.UnitPrice
            });
        }

        // ==================== PRESCRIPTION ====================

        var prescription = record.Prescription;

        if (prescription is not null)
        {
            if (prescription.Status == PrescriptionStatus.Cancelled)
            {
                if (prescription.Details.Any(d =>
                    d.Dispensations.Any()))
                {
                    return (
                        null,
                        "Đơn thuốc đã hủy nhưng có dữ liệu cấp phát.",
                        409);
                }
            }
            else
            {
                if (prescription.Status !=
                    PrescriptionStatus.Confirmed)
                {
                    return (
                        null,
                        "Đơn thuốc chưa được xác nhận.",
                        409);
                }

                if (prescription.Details.Count == 0)
                {
                    return (
                        null,
                        "Đơn thuốc không có chi tiết hợp lệ.",
                        409);
                }

                foreach (var detail in prescription.Details)
                {
                    var dispensedQuantity =
                        detail.Dispensations.Sum(
                            d => (long)d.QuantityDispensed);

                    if (detail.Quantity <= 0 ||
                        dispensedQuantity != detail.Quantity)
                    {
                        return (
                            null,
                            $"Thuốc ID {detail.MedicationId} chưa được cấp phát đủ.",
                            409);
                    }

                    if (!IsValidMoney(detail.UnitPrice))
                    {
                        return (
                            null,
                            $"Đơn giá thuốc ID {detail.MedicationId} không hợp lệ.",
                            409);
                    }

                    var lineTotal =
                        detail.Quantity * detail.UnitPrice;

                    if (!IsValidMoney(lineTotal))
                    {
                        return (
                            null,
                            "Thành tiền thuốc vượt giới hạn.",
                            409);
                    }

                    invoice.Details.Add(new InvoiceDetail
                    {
                        ItemType = InvoiceItemType.Medication,
                        ReferenceId = detail.Id,
                        Description = detail.Medication.Name,
                        Quantity = (int)dispensedQuantity,
                        UnitPrice = detail.UnitPrice,
                        LineTotal = lineTotal
                    });
                }
            }
        }

        // ==================== TOTAL ====================

        invoice.TotalAmount =
            invoice.Details.Sum(d => d.LineTotal);

        if (!IsValidMoney(invoice.TotalAmount))
        {
            return (
                null,
                "Tổng tiền hóa đơn không hợp lệ.",
                409);
        }

        // Hóa đơn 0 đồng tự động hoàn tất,
        // không tạo Payment giả.

        invoice.Status = invoice.TotalAmount == 0m
            ? InvoiceStatus.Paid
            : InvoiceStatus.Unpaid;

        return (invoice, null, 200);
    }
}