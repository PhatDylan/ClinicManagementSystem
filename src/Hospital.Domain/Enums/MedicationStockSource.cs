
namespace Hospital.Domain.Enums;

public enum MedicationStockSource
{
    // Admin lập phiếu nhập hoặc xuất thủ công.
    Manual = 1,

    // Phiếu xuất tự động khi dược sĩ cấp phát.
    Dispensation = 2
}
