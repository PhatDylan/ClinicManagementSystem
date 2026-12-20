using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class Prescription : BaseEntity
{
    public int MedicalRecordId { get; set; }

    public MedicalRecord MedicalRecord { get; set; } = null!;

    public PrescriptionStatus Status { get; set; } = PrescriptionStatus.Draft;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string? Notes { get; set; }
    
    public ICollection<PrescriptionDetail> Details { get; set; } = new List<PrescriptionDetail>();
}
