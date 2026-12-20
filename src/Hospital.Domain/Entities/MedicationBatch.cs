using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class MedicationBatch : BaseEntity
{
    public int MedicationId { get; set; }

    public Medication Medication { get; set; } = null!;

    // Mã lô thuốc.
    // Null đối với tồn kho cũ chưa được xác minh.

    public string? BatchNumber { get; set; }

    // Hạn sử dụng của lô thuốc.
    // Null: chưa xác minh hạn sử dụng.

    public DateOnly? ExpiryDate { get; set; }

    // Số lượng tồn thực tế còn lại của lô.

    public int Stock { get; set; }

    // Thời điểm ghi nhận lô vào hệ thống.

    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;

    // Kiểm soát cập nhật đồng thời.

    public byte[] RowVersion { get; set; } = [];

    // Lịch sử nhập xuất của lô thuốc.

    public ICollection<MedicationStockDocumentLineBatch> StockDocumentLineBatches { get; set; } = [];
}