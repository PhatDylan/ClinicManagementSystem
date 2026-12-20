using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class MedicationStockDocumentLine : BaseEntity
{
    public int MedicationStockDocumentId { get; set; }

    public MedicationStockDocument Document
    { get; set; } = null!;

    public int MedicationId { get; set; }

    public Medication Medication { get; set; } = null!;

    public int Quantity { get; set; }

    // Đơn giá nhập/xuất thuốc.

    public decimal? UnitCost { get; set; }

    // Chi tiết những lô thuốc được nhập hoặc xuất.

    public ICollection<MedicationStockDocumentLineBatch> BatchAllocations { get; set; } = [];
}