using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class MedicationStocktake : BaseEntity
{
    public int MedicationId { get; set; }

    public Medication Medication { get; set; } = null!;

    // Tồn kho hệ thống tại thời điểm kiểm kê.
    public int SystemStock { get; set; }

    // Số lượng kiểm đếm thực tế.
    public int PhysicalStock { get; set; }

    // PhysicalStock - SystemStock.
    public int Difference { get; set; }

    public MedicationStocktakeStatus Status { get; set; }

    public int CountedByUserId { get; set; }

    public User CountedByUser { get; set; } = null!;

    public DateTime CountedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid RequestId { get; set; }

    public string? Notes { get; set; }
    public int UnverifiedStock { get; set; }

    public ICollection<MedicationStocktakeAllocation> Allocations { get; set; } = new List<MedicationStocktakeAllocation>();


public ICollection<MedicationStocktakeBatchSnapshot> BatchSnapshots { get; set; } = new List<MedicationStocktakeBatchSnapshot>();

}