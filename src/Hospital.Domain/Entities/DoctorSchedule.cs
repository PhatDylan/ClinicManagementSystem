using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class DoctorSchedule : BaseEntity
{
    // ==================== DOCTOR ====================

    public int DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    // ==================== CLINIC ROOM - NEW ====================

    public int? ConsultationRoomId { get; set; }

    public ConsultationRoom? ConsultationRoom { get; set; }

    // ==================== WEEKLY SCHEDULE ====================

    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public bool IsActive { get; set; } = true;

    // ==================== NAVIGATION ====================

    public ICollection<Appointment> Appointments { get; set; }
        = new List<Appointment>();
}