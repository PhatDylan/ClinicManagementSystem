using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class LabPackageItem : BaseEntity
{
    public int LabPackageId { get; set; }

    public LabPackage LabPackage { get; set; } = null!;

    public int ServiceId { get; set; }

    public Service Service { get; set; } = null!;
}
