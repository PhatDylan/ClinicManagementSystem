using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class MedicationStockDocument : BaseEntity
{
    public MedicationStockDocumentType Type { get; set; }

    public MedicationStockSource Source { get; set; } = MedicationStockSource.Manual;

    // Mỗi thao tác tạo phiếu có một mã duy nhất, tránh ghi nhận trùng khi người dùng gửi lại.
    public Guid RequestId { get; set; }

    public int CreatedByUserId { get; set; }

    public User CreatedByUser { get; set; } = null!;

    // Có giá trị khi là phiếu xuất từ cấp phát thuốc.
    public int? PrescriptionId { get; set; }

    public Prescription? Prescription { get; set; }

    public string? Notes { get; set; }

    public DateTime PostedAt { get; set; } = DateTime.UtcNow;

    // Chỉ lưu phiếu đã ghi sổ (Posted).
    // Không sửa hoặc xóa phiếu sau khi ghi sổ.
    public List<MedicationStockDocumentLine> Lines { get; set; } = [];
}
