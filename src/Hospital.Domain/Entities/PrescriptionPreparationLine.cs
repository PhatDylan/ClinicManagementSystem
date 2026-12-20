using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class PrescriptionPreparationLine : BaseEntity
{
    public int PrescriptionDetailId { get; set; }

    public PrescriptionDetail PrescriptionDetail { get; set; } = null!;

    public int PharmacistUserId { get; set; }

    public int PickedQuantity { get; set; }

    public bool IsVerified { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Ngày cuối cùng thuốc cần còn hạn.
    // Dược sĩ xác định theo đơn thuốc và thời gian sử dụng dự kiến.

    public DateOnly? UsableThrough { get; set; }

    // Mỗi lần lưu phiếu soạn sẽ tạo một phiên bản mới.
    // Tránh cấp phát từ phiếu soạn đã bị thay đổi.

    public Guid? PreparationVersion { get; set; }

    // Danh sách lô thuốc thực tế được chọn.

    public ICollection<PrescriptionPreparationBatch> BatchSelections { get; set; } = [];
}