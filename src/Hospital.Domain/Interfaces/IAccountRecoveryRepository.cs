using Hospital.Domain.Entities;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Interfaces;

public interface IAccountRecoveryRepository
{
    // ==================== FIND USER ====================

    Task<int?> FindEligibleUserIdByUsernameAsync(
        string username,
        CancellationToken ct = default);

    Task<User?> GetActiveUserAsync(
        int userId,
        CancellationToken ct = default);

    // ==================== FIND CHALLENGE OWNER ====================

    Task<int?> FindChallengeUserIdAsync(
        Guid challengeId,
        AccountOtpPurpose purpose,
        CancellationToken ct = default);

    // ==================== OTP CHALLENGE ====================

    Task<AccountOtpChallenge?> GetChallengeAsync(
        int userId,
        AccountOtpPurpose purpose,
        CancellationToken ct = default);

    Task AddChallengeAsync(
        AccountOtpChallenge challenge,
        CancellationToken ct = default);

    // ==================== EMAIL DISPATCH ====================

    Task<bool> IsDispatchCurrentAsync(
        Guid challengeId,
        DateTime nowUtc,
        CancellationToken ct = default);

    // ==================== SAVE ====================

    Task SaveChangesAsync(
        CancellationToken ct = default);

    // ==================== TRANSACTION ====================

    Task<T> InTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default);
}

// ==================== CONCURRENCY EXCEPTION ====================

public sealed class AccountRecoveryConflictException : Exception
{
    public AccountRecoveryConflictException(Exception innerException) : base("Dữ liệu khôi phục tài khoản đang được cập nhật.", innerException)
    {
        
    }
}