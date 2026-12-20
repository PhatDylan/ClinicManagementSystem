using System.ComponentModel.DataAnnotations;
using Hospital.Domain.Enums;

namespace Hospital.Application.Billing;

public sealed class CreateInvoiceDto
{
    [Range(1, int.MaxValue)]
    public int AppointmentId { get; set; }
}

public sealed class InvoiceDetailDto
{
    public int Id { get; set; }

    public InvoiceItemType ItemType { get; set; }

    public int? ReferenceId { get; set; }

    public string Description { get; set; } = "";

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }
}

// =====================================================
// INVOICE DETAIL
// =====================================================

public sealed class InvoiceDto
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal RemainingAmount { get; set; }

    public InvoiceStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<InvoiceDetailDto> Details { get; set; } = [];

    // =====================================================
    // FOLLOW-UP INFORMATION
    // =====================================================

    public int? PreviousMedicalRecordId { get; set; }

    public bool IsFollowUp =>
        PreviousMedicalRecordId.HasValue;

    public bool IsFreeFollowUp { get; set; }

    // Hóa đơn không phát sinh khoản thu.

    public bool IsZeroAmountInvoice =>
        TotalAmount == 0m;

    // Kiểm tra còn cần thanh toán hay không.

    public bool RequiresPayment =>
        RemainingAmount > 0m &&
        Status != InvoiceStatus.Paid &&
        Status != InvoiceStatus.Cancelled;

    // Id = 0 nghĩa là đang xem trước chi phí,
    // chưa tạo hóa đơn chính thức.

    public bool IsPreview => Id == 0;
}

// =====================================================
// DANH SÁCH HÓA ĐƠN CỦA LỄ TÂN
// =====================================================

public sealed class ReceptionistInvoiceDto
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }

    public string PatientName { get; set; } = "";

    public string PatientPhone { get; set; } = "";

    public decimal TotalAmount { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal RemainingAmount { get; set; }

    public InvoiceStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public bool IsZeroAmountInvoice =>
        TotalAmount == 0m;

    public bool RequiresPayment =>
        RemainingAmount > 0m &&
        Status != InvoiceStatus.Paid &&
        Status != InvoiceStatus.Cancelled;
}

// =====================================================
// PAYMENT
// =====================================================

public sealed class PayCashDto
{
    [Range(1, int.MaxValue)]
    public int InvoiceId { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999")]
    public decimal Amount { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999")]
    public decimal CashReceived { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class PaymentDto
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }

    public int CollectedByUserId { get; set; }

    public PaymentMethod Method { get; set; }

    public decimal Amount { get; set; }

    public decimal CashReceived { get; set; }

    public decimal ChangeGiven { get; set; }

    public DateTime PaidAt { get; set; }

    public string? Notes { get; set; }
}

public sealed class CashPaymentResultDto
{
    public PaymentDto Payment { get; set; } = new();

    public InvoiceDto Invoice { get; set; } = new();
}

// =====================================================
// LỊCH KHÁM CHỜ LẬP HÓA ĐƠN
// =====================================================

public sealed class PendingInvoiceAppointmentDto
{
    public int AppointmentId { get; set; }

    public string PatientName { get; set; } = "";

    public string PatientPhone { get; set; } = "";

    public DateTime? CompletedAt { get; set; }

    public List<string> ServiceNames { get; set; } = [];
}

// =====================================================
// BILLING OPTIONS
// =====================================================

public sealed class BillingOptions
{
    // Phí khám thông thường.

    public decimal? ConsultationFee { get; set; }

    // Phí tái khám có thu phí.
    //
    // Nếu null thì sử dụng ConsultationFee.
    // Nếu bác sĩ chỉ định miễn phí tái khám
    // thì không áp dụng khoản phí này.

    public decimal? FollowUpConsultationFee { get; set; }
}


public sealed class PayTransferDto
{
    [Range(1, int.MaxValue)]
    public int InvoiceId { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999")]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(100)]
    public string Reference { get; set; } = "";

    public bool VerifiedReceived { get; set; }

    [StringLength(350)]
    public string? Notes { get; set; }
}