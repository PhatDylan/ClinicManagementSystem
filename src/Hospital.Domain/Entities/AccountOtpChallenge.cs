using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class AccountOtpChallenge : BaseEntity
{
    // ==================== USER ====================

    public int UserId { get; set; }

    public User User { get; set; } = null!;

    // ==================== PURPOSE ====================

    public AccountOtpPurpose Purpose { get; set; }

    // ==================== CHALLENGE ====================

    // Mỗi lần cấp OTP mới sẽ tạo ChallengeId mới.

    public Guid ChallengeId { get; set; } = Guid.NewGuid();

    // ==================== EMAIL ====================

    // Email tại thời điểm tạo OTP.

    public string TargetEmail { get; set; } = string.Empty;

    // ==================== OTP SECURITY ====================

    // Lưu HMAC-SHA256, không lưu OTP dạng văn bản thuần.

    public byte[] OtpMac { get; set; } = [];

    // TokenVersion tại thời điểm tạo OTP.

    public int TokenVersionAtIssue { get; set; }

    // ==================== TIME ====================

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? ConsumedAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    // ==================== FAILED ATTEMPTS ====================

    public int FailedAttempts { get; set; }

    public DateTime AttemptWindowStartedAtUtc { get; set; }

    // ==================== SEND LIMIT ====================

    public int SendCount { get; set; }

    public DateTime SendWindowStartedAtUtc { get; set; }

    public DateTime LastSentAtUtc { get; set; }

    // ==================== CONCURRENCY ====================

    public byte[] RowVersion { get; set; } = [];
}