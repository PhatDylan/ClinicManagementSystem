using Hospital.Domain.Enums;

namespace Hospital.Domain.Reports;

// =====================================================
// APPOINTMENT REPORT
// =====================================================

public sealed record AppointmentReportRow(
    DateTime AppointmentDate,
    AppointmentStatus Status
);

// =====================================================
// INVOICE REPORT
// =====================================================

public sealed record InvoiceReportRow(
    DateTime CreatedAt,
    decimal TotalAmount,
    decimal PaidAmount,
    InvoiceStatus Status
);

// =====================================================
// PAYMENT REPORT
// =====================================================

public sealed record PaymentReportRow(
    DateTime PaidAt,
    decimal Amount,
    PaymentMethod Method
);

// =====================================================
// SERVICE USAGE
// =====================================================

public sealed record ServiceUsageRow(
    int ServiceId,
    string ServiceName,
    int OrderCount
);

// =====================================================
// MEDICATION BATCH REPORT
// =====================================================
    
public sealed record MedicationBatchReportRow(
    int Id,
    string? BatchNumber,
    DateOnly? ExpiryDate,
    int Stock
);

// =====================================================
// MEDICATION STOCK
// =====================================================

public sealed record MedicationStockRow(
    int Id,
    string Name,
    string Unit,
    int Stock,
    decimal Price,
    int ReservedStock,
    List<MedicationBatchReportRow> Batches
);

// =====================================================
// APPOINTMENT ACTIVITY
// =====================================================

public sealed record AppointmentActivityRow(
    DateTime AppointmentDate,
    AppointmentStatus Status,
    int DoctorId,
    bool IsFollowUp
);

// =====================================================
// DOCTOR ACTIVITY
// =====================================================

public sealed record DoctorActivityRow(
    int DoctorId,
    string DoctorName,
    string Specialty,
    bool IsActive
);