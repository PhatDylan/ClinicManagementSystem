using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class Medication : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string Unit { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    // Tổng tồn thực tế của các lô thuốc.

    public int Stock { get; set; }

    // Số lượng thuốc đã giữ cho các đơn xác nhận.

    public int ReservedStock { get; set; }

    // Tồn khả dụng theo số lượng vật lý.
    // Chưa loại trừ thuốc hết hạn.
    // Tồn đủ điều kiện cấp phát sẽ được tính tại Repository.

    public int AvailableStock => Stock - ReservedStock;

    public bool IsActive { get; set; } = true;

    // Ngưỡng cảnh báo tồn khả dụng.

    public int LowStockThreshold { get; set; } = 10;

    public byte[] RowVersion { get; set; } = [];

    // ==================== PRESCRIPTION ====================

    public ICollection<PrescriptionDetail> PrescriptionDetails { get; set; } = new List<PrescriptionDetail>();

    // ==================== MEDICATION BATCHES ====================

    public ICollection<MedicationBatch> Batches { get; set; } = new List<MedicationBatch>();
}