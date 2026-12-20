using System.ComponentModel.DataAnnotations;
using Hospital.Domain.Enums;

namespace Hospital.Application.MedicationStock;

// =====================================================
// BATCH SELECTION
// =====================================================

public sealed class StockBatchSelectionDto
{
    [Range(1, int.MaxValue)]
    public int BatchId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}

// =====================================================
// STOCK DOCUMENT INPUT
// =====================================================

public sealed class StockDocumentLineInputDto
{
    [Range(1, int.MaxValue)]
    public int MedicationId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Range(0, 1000000000)]
    public decimal? UnitCost { get; set; }

    // ==================== IMPORT ====================

    [StringLength(100)]
    public string? BatchNumber { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    // ==================== EXPORT ====================

    public List<StockBatchSelectionDto> Batches
    { get; set; } = [];
}

// =====================================================
// POST STOCK DOCUMENT
// =====================================================

public sealed class PostStockDocumentDto
{
    public Guid RequestId { get; set; }

    public MedicationStockDocumentType Type { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [Required, MinLength(1)]
    public List<StockDocumentLineInputDto> Lines
    { get; set; } = [];
}

// =====================================================
// STOCK DOCUMENT BATCH OUTPUT
// =====================================================

public sealed class StockDocumentBatchDto
{
    public int BatchId { get; set; }

    public string? BatchNumber { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    public int Quantity { get; set; }
}

// =====================================================
// STOCK DOCUMENT LINE OUTPUT
// =====================================================

public sealed class StockDocumentLineDto
{
    public int MedicationId { get; set; }

    public string MedicationName { get; set; } = "";

    public string Unit { get; set; } = "";

    public int Quantity { get; set; }

    public decimal? UnitCost { get; set; }

    public List<StockDocumentBatchDto> Batches
    { get; set; } = [];
}

// =====================================================
// STOCK DOCUMENT OUTPUT
// =====================================================

public sealed class StockDocumentDto
{
    public int Id { get; set; }

    public Guid RequestId { get; set; }

    public MedicationStockDocumentType Type { get; set; }

    public MedicationStockSource Source { get; set; }

    public int CreatedByUserId { get; set; }

    public string? CreatedByUsername { get; set; }

    public int? PrescriptionId { get; set; }

    public DateTime PostedAt { get; set; }

    public string? Notes { get; set; }

    public List<StockDocumentLineDto> Lines
    { get; set; } = [];
}

// =====================================================
// MEDICATION BATCH
// =====================================================

public sealed class MedicationBatchDto
{
    public int Id { get; set; }

    public int MedicationId { get; set; }

    public string? BatchNumber { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    public int Stock { get; set; }

    public DateTime ReceivedAt { get; set; }

    public int? DaysUntilExpiry { get; set; }

    // Valid
    // ExpiringSoon
    // Expired
    // Unverified

    public string ExpiryStatus { get; set; } = "";

    public bool IsUsable { get; set; }
}

// =====================================================
// MEDICATION STOCK ALERT
// =====================================================

public sealed class MedicationStockAlertDto
{
    public int MedicationId { get; set; }

    public string MedicationName { get; set; } = "";

    public string Unit { get; set; } = "";

    // Tổng tồn vật lý.

    public int Stock { get; set; }

    public int ReservedStock { get; set; }

    public int AvailableStock { get; set; }

    public int LowStockThreshold { get; set; }

    // ==================== USABLE STOCK ====================

    // Tổng số lượng thuốc còn hạn và có mã lô.

    public long UsableStock { get; set; }

    // Tồn đủ điều kiện về hạn sử dụng sau khi trừ giữ chỗ.

    public long UsableAvailableStock { get; set; }

    // Số lượng thuốc giữ chỗ đang thiếu nguồn còn hạn.

    public long ReservationShortage { get; set; }

    // ==================== EXPIRY ====================

    public int ExpiringSoonBatchCount { get; set; }

    public int ExpiredBatchCount { get; set; }

    public int UnverifiedBatchCount { get; set; }

    public long ExpiringSoonStock { get; set; }

    public long ExpiredStock { get; set; }

    public long UnverifiedStock { get; set; }

    public int ExpiryWarningDays { get; set; } = 30;

    // ==================== STOCK CONSISTENCY ====================

    public bool HasStockMismatch { get; set; }

    // ==================== ALERT LEVEL ====================

    // StockMismatch
    // ReservationShortage
    // OutOfStock
    // LowStock
    // Expiry
    // Normal

    public string AlertLevel { get; set; } = "";
}

// =====================================================
// UPDATE STOCK THRESHOLD
// =====================================================

public sealed class UpdateStockThresholdDto
{
    [Range(0, int.MaxValue)]
    public int Threshold { get; set; }
}

// ====== Kiểm kê thuốc ======

public sealed class CreateMedicationStocktakeDto
{
    public Guid RequestId { get; set; }

    public int MedicationId { get; set; }

    public int PhysicalStock { get; set; }

    public string? Notes { get; set; }
}

public sealed class AllocateMedicationStocktakeDto
{
    public Guid RequestId { get; set; }

    public int SourceBatchId { get; set; }

    public string TargetBatchNumber { get; set; } = string.Empty;

    public DateOnly TargetExpiryDate { get; set; }

    public int Quantity { get; set; }

    public string? Notes { get; set; }
}

public sealed class VerifyUnverifiedMedicationBatchDto
{
    public Guid RequestId { get; set; }

    public int MedicationId { get; set; }

    public int SourceBatchId { get; set; }

    public int ActualQuantity { get; set; }

    public List<VerifiedMedicationBatchInputDto> Batches { get; set; } = [];

    public string? Notes { get; set; }
}

public sealed class VerifiedMedicationBatchInputDto
{
    public string BatchNumber { get; set; } = string.Empty;

    public DateOnly ExpiryDate { get; set; }

    public int Quantity { get; set; }
}

public sealed class MedicationStocktakeAllocationDto
{
    public int Id { get; set; }

    public int SourceBatchId { get; set; }

    public string? SourceBatchNumber { get; set; }

    public DateOnly? SourceExpiryDate { get; set; }

    public int TargetBatchId { get; set; }

    public string TargetBatchNumber { get; set; } = string.Empty;

    public DateOnly TargetExpiryDate { get; set; }

    public int Quantity { get; set; }

    public int CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}

public sealed class MedicationStocktakeDto
{
    public int Id { get; set; }

    public Guid RequestId { get; set; }

    public int MedicationId { get; set; }

    public string MedicationName { get; set; } = string.Empty;

    public string Unit { get; set; } = string.Empty;

    public int SourceBatchId { get; set; }

    public string? SourceBatchNumber { get; set; }

    public int? SourceBatchStockAtCount { get; set; }

    public bool IsAggregateStocktake { get; set; }

    public int SystemStock { get; set; }

    public int PhysicalStock { get; set; }

    public int Difference { get; set; }

    public MedicationStocktakeStatus Status { get; set; }

    public int CountedByUserId { get; set; }

    public string? CountedByUsername { get; set; }

    public DateTime CountedAtUtc { get; set; }

    public string? Notes { get; set; }

    public int AllocatedQuantity { get; set; }

    public int RemainingUnverifiedQuantity { get; set; }

    public List<MedicationStocktakeAllocationDto> Allocations { get; set; }
        = [];
}