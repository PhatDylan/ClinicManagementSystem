using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class ServiceOrder : BaseEntity
{
    public int MedicalRecordId { get; set; }

    public MedicalRecord MedicalRecord { get; set; } = null!;

    public int ServiceId { get; set; }

    public Service Service { get; set; } = null!;

    public ServiceOrderStatus Status { get; set; } = ServiceOrderStatus.Ordered;

    public DateTime OrderedAt { get; set; } = DateTime.UtcNow;

    public decimal UnitPrice { get; set; }

    public string? Notes { get; set; }
    
    public LabResult? LabResult { get; set; }

    public int? LabRequestId { get; set; }

    public LabRequest? LabRequest { get; set; }
    
}
