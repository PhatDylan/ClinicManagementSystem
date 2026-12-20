
using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class LabRequest : BaseEntity
{
    public Guid RequestKey { get; set; } = Guid.NewGuid();

    public int MedicalRecordId { get; set; }

    public MedicalRecord MedicalRecord { get; set; } = null!;

    public int DoctorUserId { get; set; }

    public User DoctorUser { get; set; } = null!;

    public int? LabPackageId { get; set; }

    public LabPackage? LabPackage { get; set; }

    public string? Notes { get; set; }

    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

    // Các xét nghiệm thực tế thuộc phiếu.
    public ICollection<ServiceOrder> ServiceOrders { get; set; } = new List<ServiceOrder>();
}
