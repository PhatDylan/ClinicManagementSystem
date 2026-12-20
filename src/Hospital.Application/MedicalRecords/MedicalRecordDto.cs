using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Hospital.Domain.Enums;

namespace Hospital.Application.MedicalRecords;

public sealed class MedicalRecordDto
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }

    public int PatientId { get; set; }

    public int DoctorId { get; set; }

    public string? Symptoms { get; set; }

    public string? Diagnosis { get; set; }

    public string? Treatment { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public MedicalRecordStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    // ==================== PATIENT ====================

    public string PatientName { get; set; } = "";

    public string? PatientPhone { get; set; }

    public DateTime? PatientDateOfBirth { get; set; }

    public string? PatientGender { get; set; }

    // ==================== DOCTOR ====================

    public string DoctorName { get; set; } = "";

    public DateTime AppointmentDate { get; set; }

    // ==================== WORKFLOW FLAGS ====================

    public bool HasLabOrders { get; set; }

    public bool HasPrescription { get; set; }

    public bool HasPendingLabOrders { get; set; }

    public bool HasPendingServiceOrders { get; set; }

    public bool HasUnconfirmedPrescription { get; set; }

    public bool IsReadOnly { get; set; }

    public bool CanComplete { get; set; }

    // ==================== PREVIOUS MEDICAL RECORD ====================

    // Bệnh án lần trước nếu đây là một lượt tái khám.

    public int? PreviousMedicalRecordId { get; set; }

    public bool IsFollowUpVisit =>
        PreviousMedicalRecordId.HasValue;

    // ==================== NEXT FOLLOW-UP ====================

    // Lịch tái khám tiếp theo do bệnh án này chỉ định.

    public bool RequiresFollowUp { get; set; }

    public int? FollowUpAppointmentId { get; set; }

    public DateOnly? FollowUpProposedDate { get; set; }

    public string? FollowUpNotes { get; set; }

    public bool IsFreeFollowUp { get; set; }

    public AppointmentStatus? FollowUpStatus { get; set; }

    public DateTime? FollowUpRequestedAt { get; set; }

    public DateTime? FollowUpConfirmedAt { get; set; }

    public DateTime? FollowUpAppointmentDate { get; set; }

    public string? FollowUpCancellationReason { get; set; }

    // ==================== REGISTERED SERVICES ====================

    public List<RegisteredServiceInfoDto>
        RegisteredServices { get; set; } = [];

    // ==================== SERVICE ORDERS ====================

    public List<MedicalRecordServiceOrderDto>
        ServiceOrders { get; set; } = [];

    // ==================== LAB RESULTS ====================

    public List<MedicalRecordLabResultDto>
        LabResults { get; set; } = [];

    // ==================== PRESCRIPTION ====================

    public MedicalRecordPrescriptionDto?
        Prescription { get; set; }
}

public sealed class RegisteredServiceInfoDto
{
    public int ServiceId { get; set; }

    public string ServiceName { get; set; } = "";

    public bool RequiresLabResult { get; set; }

    public decimal ReferencePrice { get; set; }
}

// ==================== SERVICE ORDER SUMMARY ====================

public sealed class MedicalRecordServiceOrderDto
{
    public int Id { get; set; }

    public int MedicalRecordId { get; set; }

    public int ServiceId { get; set; }

    public int? LabRequestId { get; set; }

    public string ServiceName { get; set; } = "";

    public bool RequiresLabResult { get; set; }

    public decimal UnitPrice { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ServiceOrderStatus Status { get; set; }

    public DateTime OrderedAt { get; set; }

    public string? Notes { get; set; }

    public int? LabResultId { get; set; }

    public bool HasConfirmedResult { get; set; }
}

// ==================== LAB RESULT SUMMARY ====================

public sealed class MedicalRecordLabResultDto
{
    public int Id { get; set; }

    public int ServiceOrderId { get; set; }

    public int MedicalRecordId { get; set; }

    public string ServiceName { get; set; } = "";

    public string ResultText { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public LabResultStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ConfirmedAt { get; set; }
}

// ==================== PRESCRIPTION SUMMARY ====================

public sealed class MedicalRecordPrescriptionDto
{
    public int Id { get; set; }

    public int MedicalRecordId { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public PrescriptionStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? Notes { get; set; }

    public bool IsDispensed { get; set; }

    public decimal TotalAmount { get; set; }

    public List<MedicalRecordPrescriptionDetailDto>
        Details { get; set; } = [];
}

public sealed class MedicalRecordPrescriptionDetailDto
{
    public int Id { get; set; }

    public int MedicationId { get; set; }

    public string MedicationName { get; set; } = "";

    public string Unit { get; set; } = "";

    public int Quantity { get; set; }

    public string Dosage { get; set; } = "";

    public decimal UnitPrice { get; set; }

    public decimal TotalAmount { get; set; }
}

// =====================================================
// CREATE MEDICAL RECORD
// =====================================================

public sealed class CreateMedicalRecordDto
{
    [Range(1, int.MaxValue)]
    public int AppointmentId { get; set; }

    [StringLength(2000)]
    public string? Symptoms { get; set; }

    [StringLength(2000)]
    public string? Diagnosis { get; set; }

    [StringLength(2000)]
    public string? Treatment { get; set; }

    // ==================== FOLLOW-UP ====================

    public bool? RequiresFollowUp { get; set; }

    public DateOnly? FollowUpProposedDate { get; set; }

    [StringLength(2000)]
    public string? FollowUpNotes { get; set; }

    public bool IsFreeFollowUp { get; set; }
}

// =====================================================
// UPDATE MEDICAL RECORD
// =====================================================

public sealed class UpdateMedicalRecordDto
{
    [StringLength(2000)]
    public string? Symptoms { get; set; }

    [StringLength(2000)]
    public string? Diagnosis { get; set; }

    [StringLength(2000)]
    public string? Treatment { get; set; }

    // ==================== FOLLOW-UP ====================

    // null: không thay đổi chỉ định tái khám.
    // true: tạo hoặc cập nhật chỉ định.
    // false: bác sĩ bỏ chỉ định tái khám.

    public bool? RequiresFollowUp { get; set; }

    public DateOnly? FollowUpProposedDate { get; set; }

    [StringLength(2000)]
    public string? FollowUpNotes { get; set; }

    public bool IsFreeFollowUp { get; set; }
}