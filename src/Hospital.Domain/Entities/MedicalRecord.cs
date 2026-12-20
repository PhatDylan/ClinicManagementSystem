using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class MedicalRecord : BaseEntity
{
    public int AppointmentId { get; set; }

    public Appointment Appointment { get; set; } = null!;

    public string? Symptoms { get; set; }

    public string? Diagnosis { get; set; }

    public string? Treatment { get; set; }

    public MedicalRecordStatus Status { get; set; } = MedicalRecordStatus.Draft;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ServiceOrder> ServiceOrders { get; set; } = new List<ServiceOrder>();

    public Prescription? Prescription { get; set; }

    public ICollection<LabRequest> LabRequests { get; set; } = new List<LabRequest>();

    public Appointment? FollowUpAppointment { get; set; }
}