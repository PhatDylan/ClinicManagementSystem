
using System.ComponentModel.DataAnnotations;
using Hospital.Domain.Enums;

namespace Hospital.Application.LabRequests;

// ==================== TẠO GÓI ====================

public sealed class CreateLabPackageDto
{
    [Required]
    [StringLength(150, MinimumLength = 3)]
    public string Name { get; set; } = "";

    [StringLength(500)]
    public string? Description { get; set; }

    [Required, MinLength(1)]
    public List<int> ServiceIds { get; set; } = [];
}

public sealed class LabPackageItemDto
{
    public int ServiceId { get; set; }

    public string ServiceName { get; set; } = "";

    public decimal ReferencePrice { get; set; }
}

public sealed class LabPackageDto
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    // Tổng giá các xét nghiệm theo danh mục hiện tại.
    // Không phải một khoản tiền thu thêm.
    public decimal ReferenceTotal { get; set; }

    public List<LabPackageItemDto> Items { get; set; } = [];
}

// ==================== TẠO PHIẾU ====================

public sealed class CreateLabRequestDto
{
    public Guid RequestKey { get; set; }

    [Range(1, int.MaxValue)]
    public int MedicalRecordId { get; set; }

    // Chọn gói HOẶC danh sách xét nghiệm riêng lẻ.
    public int? LabPackageId { get; set; }

    public List<int> ServiceIds { get; set; } = [];

    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class LabRequestItemDto
{
    public int ServiceOrderId { get; set; }

    public int ServiceId { get; set; }

    public string ServiceName { get; set; } = "";

    public decimal UnitPrice { get; set; }

    public ServiceOrderStatus Status { get; set; }
}

public sealed class LabRequestDto
{
    public int Id { get; set; }

    public Guid RequestKey { get; set; }

    public int MedicalRecordId { get; set; }

    public int PatientId { get; set; }

    public string PatientName { get; set; } = "";

    public int DoctorUserId { get; set; }

    public int? LabPackageId { get; set; }

    public string? LabPackageName { get; set; }

    public string? Notes { get; set; }

    public DateTime RequestedAt { get; set; }

    public List<LabRequestItemDto> Items { get; set; } = [];
}
