using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class Doctor : BaseEntity
{
    public int? UserId { get; set; }

    public User? User { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Specialty { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    // ==================== PROFESSIONAL INFORMATION ====================

    public string? Qualification { get; set; }

    public int? YearsOfExperience { get; set; }

    public string? Biography { get; set; }

    // ==================== CLINIC ROOM - NEW ====================

    public string? ClinicRoom { get; set; }

    // ==================== STATUS ====================

    public bool IsActive { get; set; } = true;

    // ==================== NAVIGATION ====================

    public ICollection<DoctorSchedule> DoctorSchedules { get; set; }
        = new List<DoctorSchedule>();

    public ICollection<Appointment> Appointments { get; set; }
        = new List<Appointment>();
}