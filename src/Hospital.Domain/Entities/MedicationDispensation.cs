using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class MedicationDispensation : BaseEntity
{
    public int PrescriptionDetailId { get; set; }

    public PrescriptionDetail PrescriptionDetail { get; set; } = null!;

    public int PharmacistUserId { get; set; }

    public User Pharmacist { get; set; } = null!;

    public int QuantityDispensed { get; set; }

    public DateTime DispensedAt { get; set; } = DateTime.UtcNow;
    
    public string? Notes { get; set; }
}
