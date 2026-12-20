namespace Hospital.Domain.Enums;

public enum MedicationStocktakeStatus
{
    // Đã kiểm kê, tồn hệ thống bằng tồn thực tế.
    ReadyForAllocation = 1,

    // Có chênh lệch, chưa được phép phân bổ.
    Discrepancy = 2,

    // Đã phân bổ một phần.
    PartiallyAllocated = 3,

    // Đã phân bổ hết số lượng lô tồn cũ.
    Allocated = 4
}