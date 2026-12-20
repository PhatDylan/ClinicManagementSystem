using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class MedicationStocktakeAllocation : BaseEntity
{
    public int StocktakeId { get; set; }

    public MedicationStocktake Stocktake { get; set; } = null!;

    // Lô tồn cũ chưa xác minh.
    public int SourceBatchId { get; set; }

    public MedicationBatch SourceBatch { get; set; } = null!;

    // Lô mới đã xác minh.
    public int TargetBatchId { get; set; }

    public MedicationBatch TargetBatch { get; set; } = null!;

    public int Quantity { get; set; }

    public int CreatedByUserId { get; set; }

    public User CreatedByUser { get; set; } = null!;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    // Chống gửi trùng thao tác phân bổ.
    public Guid RequestId { get; set; }
    public string? Notes { get; set; }
}