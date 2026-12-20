    using Hospital.Domain.Enums;

    namespace Hospital.Application.Interfaces;

    public interface IAccountOtpEmailQueue
    {
        bool TryEnqueue(AccountOtpEmailJob job);
    }

    // ==================== EMAIL JOB ====================

    public sealed class AccountOtpEmailJob
    {
        public Guid ChallengeId { get; init; }

        public string RecipientEmail { get; init; }
            = string.Empty;

        public string RecipientName { get; init; }
            = string.Empty;

        public string OtpCode { get; init; }
            = string.Empty;

        public AccountOtpPurpose Purpose { get; init; }

        public DateTime ExpiresAtUtc { get; init; }
    }