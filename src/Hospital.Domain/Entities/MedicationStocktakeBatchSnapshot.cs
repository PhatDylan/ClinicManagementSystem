
using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class MedicationStocktakeBatchSnapshot : BaseEntity
{
    public int StocktakeId { get; set; }

    public MedicationStocktake Stocktake { get; set; } = null!;

    public int SourceBatchId { get; set; }

    public MedicationBatch SourceBatch { get; set; } = null!;

    // Số lượng lô tại thời điểm kiểm kê.
    public int StockAtCount { get; set; }
}
