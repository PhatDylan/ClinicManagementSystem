using System.ComponentModel.DataAnnotations;
using Hospital.Domain.Enums;

namespace Hospital.Application.Appointments;

// ==================== DOCTOR SCHEDULE ====================

public sealed class DoctorScheduleDto
{
    public int Id { get; set; }

    public int DoctorId { get; set; }

    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public bool IsActive { get; set; }

    public int? ConsultationRoomId { get; set; }

    public string? ClinicRoom { get; set; }
    public bool IsSubstitute { get; set; }
    public DateOnly? SubstituteDate { get; set; }
}

public sealed class SaveDoctorScheduleDto
{
    [Range(1, int.MaxValue)]
    public int DoctorId { get; set; }

    [Range(0, 6)]
    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Vui lòng chọn phòng khám.")]
    public int ConsultationRoomId { get; set; }
}

public sealed class DispatchDoctorScheduleRequest
{
    [Range(1, int.MaxValue)]
    public int SubstituteDoctorId { get; set; }

    [Range(1, int.MaxValue)]
    public int ConsultationRoomId { get; set; }

    public DateOnly Date { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public bool UpdateRecurringSchedule { get; set; }

    public bool NotifyAffectedUsers { get; set; } = true;

    public bool NoSubstitute { get; set; }

}

/// <summary>Request data for moving one booked appointment to another open slot.</summary>
public sealed class RescheduleBookedAppointmentDto
{
    [Range(1, int.MaxValue)]
    public int DoctorId { get; set; }

    [Required]
    public DateTimeOffset? AppointmentDate { get; set; }

    [Range(1, int.MaxValue)]
    public int DoctorScheduleId { get; set; }

    [Range(1, int.MaxValue)]
    public int ConsultationRoomId { get; set; }
}

public sealed class DoctorScheduleDispatchContextDto
{
    public int DoctorScheduleId { get; set; }

    public DateOnly Date { get; set; }

    public int BookedAppointmentCount { get; set; }
}

public sealed class DoctorScheduleDispatchResultDto
{
    public int DoctorScheduleId { get; set; }

    public DateOnly Date { get; set; }

    public int UpdatedAppointmentCount { get; set; }

    public bool UpdatedRecurringSchedule { get; set; }
}

// ==================== APPOINTMENT ====================

public sealed class AppointmentDto
{
    public int Id { get; set; }

    public int PatientId { get; set; }

    public int DoctorId { get; set; }

    public DateTime AppointmentDate { get; set; }

    public int DurationMinutes { get; set; }

    public AppointmentStatus Status { get; set; }

    public AppointmentSource Source { get; set; }

    public string? Notes { get; set; }

    // ==================== PATIENT ====================

    public string PatientName { get; set; } = "";

    public DateTime? PatientDateOfBirth { get; set; }

    public string? PatientGender { get; set; }

    // ==================== DOCTOR ====================

    public string DoctorName { get; set; } = "";

    public string DoctorSpecialty { get; set; } = "";

    // ==================== ROOM SNAPSHOT ====================

    public int? DoctorScheduleId { get; set; }

    public int? ConsultationRoomId { get; set; }

    public string? ClinicRoomSnapshot { get; set; }

    // Giữ tên thuộc tính cũ để tương thích Frontend.
    // Không lấy phòng mặc định của Doctor nữa.

    public string? DoctorClinicRoom => ClinicRoomSnapshot;

    // ==================== MEDICAL RECORD ====================

    public int? MedicalRecordId { get; set; }

    // ==================== FOLLOW-UP ====================

    public int? PreviousMedicalRecordId { get; set; }

    public bool IsFollowUp =>
        PreviousMedicalRecordId.HasValue;

    public DateOnly? FollowUpProposedDate { get; set; }

    public string? FollowUpNotes { get; set; }

    public bool IsFreeFollowUp { get; set; }

    public DateTime? FollowUpRequestedAt { get; set; }

    public DateTime? FollowUpConfirmedAt { get; set; }

    public int? FollowUpConfirmedByUserId { get; set; }

    public DateTime? FollowUpReminderSentAt { get; set; }

    public DateTime? CheckedInAt { get; set; }

    public string? CancellationReason { get; set; }

    public DateTime? FollowUpAppointmentDate { get; set; }

    public bool PreviousMedicalRecordCompleted { get; set; }

    public bool CanConfirmFollowUp { get; set; }

    public bool CanRescheduleFollowUp { get; set; }

    public List<AppointmentRegisteredServiceDto>
        RegisteredServices { get; set; } = [];
}

// ==================== COUNTER BOOKING ====================

public sealed class CreateAppointmentDto
{
    [Range(1, int.MaxValue)]
    public int PatientId { get; set; }

    [Range(1, int.MaxValue)]
    public int DoctorId { get; set; }

    public List<int> ServiceIds { get; set; } = [];

    [Required]
    public DateTimeOffset? AppointmentDate { get; set; }

    [Range(30, 30)]
    public int DurationMinutes { get; set; } = 30;

    [StringLength(500)]
    public string? Notes { get; set; }

    [Range(1, int.MaxValue)]
    public int? DoctorScheduleId { get; set; }

    [Range(1, int.MaxValue)]
    public int? ConsultationRoomId { get; set; }
}

// ==================== ONLINE BOOKING ====================

public sealed class PatientBookAppointmentDto
{
    [Range(1, int.MaxValue)]
    public int DoctorId { get; set; }

    [Required]
    public DateTimeOffset? AppointmentDate { get; set; }

    [Range(30, 30)]
    public int DurationMinutes { get; set; } = 30;

    [StringLength(500)]
    public string? Notes { get; set; }

    public List<int> ServiceIds { get; set; } = [];

    [Range(1, int.MaxValue)]
    public int? DoctorScheduleId { get; set; }

    [Range(1, int.MaxValue)]
    public int? ConsultationRoomId { get; set; }
}

// ==================== REGISTERED SERVICES ====================

public sealed class AppointmentRegisteredServiceDto
{
    public int Id { get; set; }

    public int ServiceId { get; set; }

    public string ServiceName { get; set; } = "";

    public decimal ReferencePrice { get; set; }

    public DateTime RegisteredAt { get; set; }
}

public sealed class BookableServiceDto
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string? Description { get; set; }

    public decimal Price { get; set; }
}

// ==================== FOLLOW-UP ====================

public sealed class ConfirmFollowUpDto
{
    [Required]
    public DateTimeOffset? AppointmentDate { get; set; }

    [Range(1, int.MaxValue)]
    public int? DoctorScheduleId { get; set; }

    [Range(1, int.MaxValue)]
    public int? ConsultationRoomId { get; set; }
}

// ==================== FOLLOW-UP SLOT ====================

public sealed class FollowUpSlotDto
{
    public DateOnly Date { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public DateTimeOffset AppointmentDate { get; set; }

    public int DurationMinutes { get; set; }

    public int DoctorScheduleId { get; set; }

    public int ConsultationRoomId { get; set; }

    public string DoctorClinicRoom { get; set; } = "";

    public int DoctorId { get; set; }

    public string DoctorName { get; set; } = "";
}

// ==================== NORMAL BOOKING SLOT ====================

public sealed class AppointmentSlotDto
{
    public DateOnly Date { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public DateTimeOffset AppointmentDate { get; set; }

    public int DoctorScheduleId { get; set; }

    public int ConsultationRoomId { get; set; }

    public string DoctorClinicRoom { get; set; } = "";

    public int DoctorId { get; set; }

    public string DoctorName { get; set; } = "";

    public bool IsSubstitute { get; set; }
}

public sealed class AppointmentAvailableDateDto
{
    public DateOnly Date { get; set; }

    public DayOfWeek DayOfWeek { get; set; }

    public List<AppointmentSlotDto>
        AvailableSlots { get; set; } = [];
}

public sealed class AppointmentAvailabilityDto
{
    public int DoctorId { get; set; }

    public string DoctorName { get; set; } = "";

    public string DoctorSpecialty { get; set; } = "";

    public string? DoctorClinicRoom { get; set; }

    public DateOnly FromDate { get; set; }

    public DateOnly ToDate { get; set; }

    public int DurationMinutes { get; set; } = 30;

    public List<DoctorScheduleDto> Schedules { get; set; } = [];

    public List<AppointmentAvailableDateDto>
        Dates { get; set; } = [];
}

// ==================== ROOM HISTORY ====================

public sealed class AppointmentRoomHistoryDto
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }

    public int DoctorScheduleId { get; set; }

    public int ConsultationRoomId { get; set; }

    public string ClinicRoomSnapshot { get; set; } = "";

    public DateTime AppointmentDateUtc { get; set; }

    public AppointmentRoomChangeType ChangeType { get; set; }

    public DateTime RecordedAtUtc { get; set; }

    public int? ChangedByUserId { get; set; }
}   