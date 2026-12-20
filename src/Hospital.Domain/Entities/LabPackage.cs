
using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class LabPackage : BaseEntity
{
    public string Name { get; set; } = "";

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<LabPackageItem> Items { get; set; } = new List<LabPackageItem>();

    public ICollection<LabRequest> LabRequests { get; set; } = new List<LabRequest>();
}
