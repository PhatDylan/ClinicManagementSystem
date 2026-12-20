using System.ComponentModel.DataAnnotations;
using Hospital.Application.Patients;

namespace Hospital.Application.AccountRecoveryOtps;

// ==================== REQUEST EMAIL VERIFICATION ====================

public sealed class RequestEmailVerificationDto
{
    [Required]
    [StringLength(1024)]
    public string CurrentPassword { get; set; } = "";

    // Chỉ Admin được phép nhập Email trực tiếp.

    [EmailAddress]
    [StringLength(100)]
    public string? RecoveryEmail { get; set; }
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

    // Admin chưa thiết lập Email được nhập Email trực tiếp.

    public bool CanEnterRecoveryEmail { get; set; }
}