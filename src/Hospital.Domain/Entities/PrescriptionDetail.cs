using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class PrescriptionDetail : BaseEntity
{
    public int PrescriptionId { get; set; }

    public Prescription Prescription { get; set; } = null!;

    public int MedicationId { get; set; }

    public Medication Medication { get; set; } = null!;

    public int Quantity { get; set; }

    public string Dosage { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }
    
    public ICollection<MedicationDispensation> Dispensations { get; set; } = new List<MedicationDispensation>();
}
