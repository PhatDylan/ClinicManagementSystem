using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class Appointment : BaseEntity
{
    // ==================== PATIENT ====================

    public int PatientId { get; set; }

    public Patient Patient { get; set; } = null!;

    // ==================== DOCTOR ====================

    public int DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    // ==================== SCHEDULE ====================

    public int? DoctorScheduleId { get; set; }

    public DoctorSchedule? DoctorSchedule { get; set; }

    // ==================== CLINIC ROOM ====================

    public int? ConsultationRoomId { get; set; }

    public ConsultationRoom? ConsultationRoom { get; set; }

    public string? ClinicRoomSnapshot { get; set; }

    // ==================== APPOINTMENT ====================

    public DateTime AppointmentDate { get; set; }

    public int DurationMinutes { get; set; } = 30;

    public AppointmentStatus Status { get; set; }
        = AppointmentStatus.Booked;

    public AppointmentSource Source { get; set; }
        = AppointmentSource.Unknown;

    public string? Notes { get; set; }

    // ==================== MEDICAL RECORD ====================

    public MedicalRecord? MedicalRecord { get; set; }

    public Invoice? Invoice { get; set; }

    // ==================== REGISTERED SERVICES ====================

    public ICollection<AppointmentRegisteredService>
        RegisteredServices { get; set; }
        = new List<AppointmentRegisteredService>();

    // ==================== ROOM HISTORY ====================

    public ICollection<AppointmentRoomHistory>
        RoomHistories { get; set; }
        = new List<AppointmentRoomHistory>();

    // ==================== FOLLOW-UP ====================

    public int? PreviousMedicalRecordId { get; set; }

    public MedicalRecord? PreviousMedicalRecord { get; set; }

    public DateOnly? FollowUpProposedDate { get; set; }

    public string? FollowUpNotes { get; set; }

    public bool IsFreeFollowUp { get; set; } = false;

    public DateTime? FollowUpRequestedAt { get; set; }

    public DateTime? FollowUpConfirmedAt { get; set; }

    public int? FollowUpConfirmedByUserId { get; set; }

    // ==================== PORTAL REMINDER ====================

    // Thời điểm hệ thống tạo thông báo nhắc tái khám.

    public DateTime? FollowUpReminderSentAt { get; set; }

    // ==================== REMINDER READ STATUS - NEW ====================

    // Thời điểm bệnh nhân đã đọc thông báo.

    public DateTime? FollowUpReminderReadAt { get; set; }

    // ==================== EMAIL REMINDER - NEW ====================

    // Thời điểm SMTP chấp nhận Email.

    public DateTime? FollowUpReminderEmailSentAt { get; set; }

    // Tổng số lần thử gửi Email của đợt nhắc lịch hiện tại.

    public int FollowUpReminderEmailAttempts { get; set; }

    // Thời điểm thử gửi Email gần nhất.

    public DateTime? FollowUpReminderEmailLastAttemptAt { get; set; }

    // ==================== CHECK-IN ====================

    public DateTime? CheckedInAt { get; set; }

    public string? CancellationReason { get; set; }
}