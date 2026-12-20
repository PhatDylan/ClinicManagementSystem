namespace Hospital.Application.AccountRecoveryOtps;

public sealed class AccountRecoveryOptions
{
    public const string SectionName = "AccountRecovery";

    // ==================== OTP EXPIRATION ====================

    public int OtpExpirationMinutes { get; init; } = 5;

    // ==================== SEND LIMIT ====================

    public int ResendCooldownSeconds { get; init; } = 60;

    public int MaxSendAttempts { get; init; } = 3;

    public int SendWindowMinutes { get; init; } = 15;

    // ==================== VERIFY LIMIT ====================

    public int MaxVerifyAttempts { get; init; } = 5;

    public int VerifyWindowMinutes { get; init; } = 15;

    // ==================== CONFIG VALIDATION ====================

    public void Validate()
    {
        if (OtpExpirationMinutes is < 1 or > 5 ||

            ResendCooldownSeconds is < 60 or > 300 ||

            MaxSendAttempts is < 1 or > 3 ||

            SendWindowMinutes is < 15 or > 60 ||

            MaxVerifyAttempts is < 1 or > 5 ||

            VerifyWindowMinutes is < 15 or > 60)
        {
            throw new InvalidOperationException(
                "Cấu hình AccountRecovery không hợp lệ.");
        }
    }
}