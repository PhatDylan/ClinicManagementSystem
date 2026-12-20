using System.ComponentModel.DataAnnotations;
using Hospital.Domain.Enums;

namespace Hospital.Application.Pharmacy;

// =====================================================
// CREATE MEDICATION
// =====================================================

public sealed class CreateMedicationDto
{
    [Required, StringLength(150)]
    public string Name { get; set; } = "";

    [Required, StringLength(30)]
    public string Unit { get; set; } = "";

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(0, 1000000000)]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int Stock { get; set; }

    [Range(0, int.MaxValue)]
    public int LowStockThreshold { get; set; } = 10;
}

// =====================================================
// UPDATE MEDICATION
// =====================================================

public sealed class UpdateMedicationDto
{
    [Required, StringLength(150)]
    public string Name { get; set; } = "";

    [Required, StringLength(30)]
    public string Unit { get; set; } = "";

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(0, 1000000000)]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int Stock { get; set; }

    public bool IsActive { get; set; }

    [Range(0, int.MaxValue)]
    public int LowStockThreshold { get; set; } = 10;
}

// =====================================================
// MEDICATION OUTPUT
// =====================================================

public sealed class MedicationDto
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string Unit { get; set; } = "";

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public int Stock { get; set; }

    public int ReservedStock { get; set; }

    // Tồn vật lý chưa giữ chỗ.
    // Không đồng nghĩa với tồn thuốc đủ hạn sử dụng.

    public int AvailableStock { get; set; }

    public int LowStockThreshold { get; set; }

    public bool IsActive { get; set; }
}

// =====================================================
// CREATE PRESCRIPTION DETAIL
// =====================================================

public sealed class CreatePrescriptionDetailDto
{
    [Range(1, int.MaxValue)]
    public int MedicationId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Required, StringLength(300)]
    public string Dosage { get; set; } = "";
}

// =====================================================
// CREATE PRESCRIPTION
// =====================================================

public sealed class CreatePrescriptionDto
{
    [Range(1, int.MaxValue)]
    public int MedicalRecordId { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    [Required, MinLength(1)]
    public List<CreatePrescriptionDetailDto> Details
    { get; set; } = [];
}

// =====================================================
// PRESCRIPTION DETAIL OUTPUT
// =====================================================

public sealed class PrescriptionDetailDto
{
    public int Id { get; set; }

    public int MedicationId { get; set; }

    public string MedicationName { get; set; } = "";

    public string Unit { get; set; } = "";

    public int Quantity { get; set; }

    public string Dosage { get; set; } = "";

    public decimal UnitPrice { get; set; }
}

// =====================================================
// PRESCRIPTION OUTPUT
// =====================================================

public sealed class PrescriptionDto
{
    public int Id { get; set; }

    public int MedicalRecordId { get; set; }

    public PrescriptionStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? Notes { get; set; }

    public List<PrescriptionDetailDto> Details
    { get; set; } = [];
}

// =====================================================
// DISPENSE PRESCRIPTION INPUT
// =====================================================

public sealed class DispensePrescriptionDto
{
    [StringLength(500)]
    public string? Notes { get; set; }

    // Phiên bản phiếu soạn đang hiển thị trên Frontend.

    [Required]
    public Guid? PreparationVersion { get; set; }

    // Dược sĩ xác nhận đã đối chiếu các lô thuốc thực tế.

    public bool ConfirmVerifiedBatches { get; set; }
}

// =====================================================
// DISPENSATION BATCH OUTPUT
// =====================================================

public sealed class DispensationBatchDto
{
    public int BatchId { get; set; }

    public string? BatchNumber { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    public int Quantity { get; set; }
}

// =====================================================
// DISPENSATION OUTPUT
// =====================================================

public sealed class DispensationDto
{
    public int Id { get; set; }

    public int PrescriptionDetailId { get; set; }

    public int MedicationId { get; set; }

    public int PharmacistUserId { get; set; }

    public int QuantityDispensed { get; set; }

    public DateTime DispensedAt { get; set; }

    public List<DispensationBatchDto> Batches
    { get; set; } = [];
}

// =====================================================
// PREPARATION BATCH INPUT
// =====================================================

public sealed class SavePreparationBatchDto
{
    [Range(1, int.MaxValue)]
    public int BatchId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}

// =====================================================
// SAVE PREPARATION LINE
// =====================================================

public sealed class SavePreparationLineDto
{
    [Range(1, int.MaxValue)]
    public int PrescriptionDetailId { get; set; }

    [Range(0, int.MaxValue)]
    public int PickedQuantity { get; set; }

    public bool IsVerified { get; set; }

    // Ngày cuối cùng thuốc cần còn hạn.

    public DateOnly? UsableThrough { get; set; }

    // Các lô thực tế được chọn khi soạn thuốc.

    public List<SavePreparationBatchDto> Batches
    { get; set; } = [];
}

// =====================================================
// SAVE PRESCRIPTION PREPARATION
// =====================================================

public sealed class SavePrescriptionPreparationDto
{
    [Required, MinLength(1)]
    public List<SavePreparationLineDto> Lines
    { get; set; } = [];
}

// =====================================================
// SELECTED PREPARATION BATCH OUTPUT
// =====================================================

public sealed class PreparationBatchDto
{
    public int BatchId { get; set; }

    public string? BatchNumber { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    public int Quantity { get; set; }
}

// =====================================================
// AVAILABLE BATCH OPTION
// =====================================================

public sealed class PreparationBatchOptionDto
{
    public int BatchId { get; set; }

    public string? BatchNumber { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    public int Stock { get; set; }

    public DateTime ReceivedAt { get; set; }

    public int? DaysUntilExpiry { get; set; }

    public string ExpiryStatus { get; set; } = "";

    // Đủ điều kiện về hạn sử dụng tại thời điểm kiểm tra.
    // Không phải số lượng đã giữ riêng cho đơn thuốc này.

    public bool IsUsable { get; set; }
}

// =====================================================
// PREPARATION LINE OUTPUT
// =====================================================

public sealed class PreparationLineDto
{
    public int PrescriptionDetailId { get; set; }

    public int MedicationId { get; set; }

    public int RequiredQuantity { get; set; }

    public int PickedQuantity { get; set; }

    public bool IsVerified { get; set; }

    public int? PharmacistUserId { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateOnly? UsableThrough { get; set; }

    // Các lô đã được lưu trong phiếu soạn.

    public List<PreparationBatchDto> Batches
    { get; set; } = [];

    // Các lô hiện có trong kho, sắp xếp theo FEFO.

    public List<PreparationBatchOptionDto> AvailableBatches
    { get; set; } = [];
}

// =====================================================
// PRESCRIPTION PREPARATION OUTPUT
// =====================================================

public sealed class PrescriptionPreparationDto
{
    public int PrescriptionId { get; set; }

    public bool IsReady { get; set; }

    public Guid? PreparationVersion { get; set; }

    public List<PreparationLineDto> Lines
    { get; set; } = [];
}