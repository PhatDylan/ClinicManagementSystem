using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class LabResult : BaseEntity
{
    public int ServiceOrderId { get; set; }

    public ServiceOrder ServiceOrder { get; set; } = null!;

    public int? TechnicianUserId { get; set; }

    public User? Technician { get; set; }

    public string ResultText { get; set; } = string.Empty;

    public LabResultStatus Status { get; set; } = LabResultStatus.Draft;

    public DateTime? ConfirmedAt { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
