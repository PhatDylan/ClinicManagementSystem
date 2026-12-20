using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class Service : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public bool RequiresLabResult { get; set; }

    public bool IsActive { get; set; } = true;
    public ServiceCategory Category { get; set; } = ServiceCategory.Unclassified;
    
    public ICollection<ServiceOrder> ServiceOrders { get; set; } = new List<ServiceOrder>();
    public ICollection<AppointmentRegisteredService> AppointmentRegistrations { get; set; } = new List<AppointmentRegisteredService>();
    public ICollection<LabPackageItem> LabPackageItems { get; set; } = new List<LabPackageItem>();

}
