using System.ComponentModel.DataAnnotations;
using Hospital.Application.Patients;

namespace Hospital.Application.Auth;

public sealed class SignInDto
{
    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public sealed record AuthDto(
    int UserId,
    string Username,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions,
    string Token
);

// ==================== CHANGE PASSWORD ====================

public sealed class ChangePasswordDto
{
    [Required]
    [StringLength(1024)]
    public string CurrentPassword { get; set; } = "";

    [Required]
    [StringLength(72, MinimumLength = 12)]
    public string NewPassword { get; set; } = "";

    [Required]
    [Compare(nameof(NewPassword))]
    public string ConfirmPassword { get; set; } = "";
}

// ==================== ADMIN USER ====================

public sealed class AdminUserDto
{
    public int Id { get; set; }

    public string Username { get; set; } = "";

    public string? FullName { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public int? DoctorId { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<string> Roles { get; set; } = [];
}

// ==================== CREATE STAFF ====================

public sealed class CreateStaffUserDto
{
    [Required, StringLength(100)]
    public string Username { get; set; } = "";

    [Required, MinLength(12), MaxLength(72)]
    public string Password { get; set; } = "";

    [Required, StringLength(100)]
    public string FullName { get; set; } = "";

    [EmailAddress, StringLength(100)]
    public string? Email { get; set; }

    [StringLength(20)]
    public string? Phone { get; set; }

    [Required]
    public string Role { get; set; } = "Receptionist";

    public int? DoctorId { get; set; }
}

public sealed class ChangeStaffRoleDto
{
    [Required]
    public string Role { get; set; } = "";
}

public sealed class ChangeUserStatusDto
{
    public bool IsActive { get; set; }
}

public sealed class RequestEmailVerificationDto
{
    [Required]
    [StringLength(1024)]
    public string CurrentPassword { get; set; } = "";
}

// ==================== VERIFY EMAIL ====================

public sealed class VerifyRecoveryEmailDto
{
    [Required]
    public Guid ChallengeId { get; set; }

    [Required]
    [RegularExpression(@"^[0-9]{6}$")]
    public string OtpCode { get; set; } = "";
}

// ==================== FORGOT PASSWORD ====================

public sealed class ForgotPasswordDto
{
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Username { get; set; } = "";
}

// ==================== OTP REQUEST RESULT ====================

public sealed class OtpRequestResultDto
{
    public Guid ChallengeId { get; set; }

    public int ExpiresInSeconds { get; set; } = 300;

    public int ResendAfterSeconds { get; set; } = 60;
}

// ==================== RESET PASSWORD ====================

public sealed class ResetPasswordDto
{
    [Required]
    public Guid ChallengeId { get; set; }

    [Required]
    [RegularExpression(@"^[0-9]{6}$")]
    public string OtpCode { get; set; } = "";

    [Required]
    [PatientPassword]
    public string NewPassword { get; set; } = "";

    [Required]
    [Compare(nameof(NewPassword))]
    public string ConfirmPassword { get; set; } = "";
}

// ==================== EMAIL VERIFICATION STATUS ====================

public sealed class RecoveryEmailStatusDto
{
    public bool HasContactEmail { get; set; }

    public bool IsVerified { get; set; }

    public string? MaskedRecoveryEmail { get; set; }

    public DateTime? VerifiedAtUtc { get; set; }
}

