using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class DoctorScheduleOverride : BaseEntity
{
    public int DoctorScheduleId { get; set; }

    public DoctorSchedule DoctorSchedule { get; set; } = null!;

    public DateOnly Date { get; set; }

    public int DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public int ConsultationRoomId { get; set; }

    public ConsultationRoom ConsultationRoom { get; set; } = null!;

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public int CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
