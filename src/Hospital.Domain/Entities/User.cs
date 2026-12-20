using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class User : BaseEntity
{
    public string Username { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // ==================== TOKEN VERSION ====================

    public int TokenVersion { get; set; } = 0;

    // ==================== STAFF RECOVERY EMAIL ====================

    // Sử dụng cho Admin, Doctor, Receptionist,
    // Pharmacist và Technician.
    // Patient vẫn sử dụng RecoveryEmail trong bảng Patients.

    public string? RecoveryEmail { get; set; }

    public DateTime? EmailVerifiedAtUtc { get; set; }

    // ==================== NAVIGATION ====================

    public ICollection<UserRole> UserRoles { get; set; }
        = new List<UserRole>();

    public StaffProfile? StaffProfile { get; set; }

    public Patient? Patient { get; set; }

    public Doctor? Doctor { get; set; }

    public ICollection<AccountOtpChallenge> AccountOtpChallenges { get; set; } = new List<AccountOtpChallenge>();
}