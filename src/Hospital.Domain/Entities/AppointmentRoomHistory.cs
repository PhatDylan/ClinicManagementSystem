using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class AppointmentRoomHistory : BaseEntity
{
    // ==================== APPOINTMENT ====================

    public int AppointmentId { get; set; }

    public Appointment Appointment { get; set; } = null!;

    // ==================== SCHEDULE ====================

    public int DoctorScheduleId { get; set; }

    public DoctorSchedule DoctorSchedule { get; set; } = null!;

    // ==================== ROOM ====================

    public int ConsultationRoomId { get; set; }

    public ConsultationRoom ConsultationRoom { get; set; } = null!;

    // Lưu tên phòng tại thời điểm phát sinh nghiệp vụ.
    // Không thay đổi nếu Admin đổi tên phòng sau này.

    public string ClinicRoomSnapshot { get; set; } = "";

    // ==================== HISTORY ====================

    public DateTime AppointmentDateUtc { get; set; }

    public AppointmentRoomChangeType ChangeType { get; set; }

    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;

    public int ChangedByUserId { get; set; }

    public User ChangedByUser { get; set; } = null!;
}