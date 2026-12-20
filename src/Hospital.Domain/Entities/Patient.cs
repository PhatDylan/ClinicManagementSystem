using System.ComponentModel.DataAnnotations;
using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class Patient : BaseEntity
{
    public int? UserId { get; set; }

    public User? User { get; set; }

    public string FullName { get; set; } = string.Empty;

    public DateTime DateOfBirth { get; set; }

    public string Gender { get; set; } = string.Empty;

    public string? Phone { get; set; }

    // ==================== CONTACT EMAIL ====================

    [MaxLength(100)]
    public string? Email { get; set; }

    // ==================== VERIFIED RECOVERY EMAIL ====================

    // Chỉ được thiết lập sau khi xác minh thành công.
    // Không tự động cập nhật khi lễ tân sửa Email liên hệ.

    [MaxLength(100)]
    public string? RecoveryEmail { get; set; }

    public DateTime? EmailVerifiedAtUtc { get; set; }

    // ==================== ADDRESS ====================

    public string? Address { get; set; }

    // ==================== NAVIGATION ====================

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}