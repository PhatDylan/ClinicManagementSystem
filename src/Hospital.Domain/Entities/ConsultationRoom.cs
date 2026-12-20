using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class ConsultationRoom : BaseEntity
{
    // ==================== ROOM INFORMATION ====================

    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public string? Location { get; set; }

    public bool IsActive { get; set; } = true;

    // ==================== NAVIGATION ====================

    public ICollection<DoctorSchedule> DoctorSchedules { get; set; }
        = new List<DoctorSchedule>();

    public ICollection<Appointment> Appointments { get; set; }
        = new List<Appointment>();
}