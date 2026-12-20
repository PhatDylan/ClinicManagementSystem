using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class MedicationStockDocumentLineBatch : BaseEntity
{
    public int MedicationStockDocumentLineId { get; set; }

    public MedicationStockDocumentLine StockDocumentLine
    { get; set; } = null!;

    public int MedicationBatchId { get; set; }

    public MedicationBatch MedicationBatch
    { get; set; } = null!;

    // Số lượng nhập hoặc xuất của lô thuốc.
    // Luôn lớn hơn 0.
    // Chiều nhập/xuất được xác định từ loại phiếu kho.

    public int Quantity { get; set; }
}