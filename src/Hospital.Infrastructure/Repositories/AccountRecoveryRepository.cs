using System.Data;

using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;

using Hospital.Infrastructure.Persistence;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class AccountRecoveryRepository(
    HospitalDbContext db)
    : IAccountRecoveryRepository
{
    // =====================================================
    // BASE USER QUERY
    // =====================================================

    private IQueryable<User> UserQuery()
    {
        return db.Users

            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)

            .Include(u => u.Patient)

            .Include(u => u.Doctor)

            .Include(u => u.StaffProfile)

            .AsSingleQuery();
    }

    // =====================================================
    // FIND ACCOUNT BY USERNAME - ALL ACTORS
    // =====================================================

    public async Task<int?> FindEligibleUserIdByUsernameAsync(
        string username,
        CancellationToken ct = default)
    {
        var user = await UserQuery()

            .AsNoTracking()

            .FirstOrDefaultAsync(
                u => u.Username == username &&
                     u.IsActive,
                ct);

        if (user is null ||
            AccountRecoveryIdentity.GetRole(user) is null)
        {
            return null;
        }

        return user.Id;
    }

    // =====================================================
    // GET ACTIVE USER
    // =====================================================

    public async Task<User?> GetActiveUserAsync(
        int userId,
        CancellationToken ct = default)
    {
        var user = await UserQuery()

            .AsTracking()

            .FirstOrDefaultAsync(
                u => u.Id == userId &&
                     u.IsActive,
                ct);

        if (user is null ||
            AccountRecoveryIdentity.GetRole(user) is null)
        {
            return null;
        }

        return user;
    }

    // =====================================================
    // FIND CHALLENGE OWNER
    // =====================================================

    public Task<int?> FindChallengeUserIdAsync(
        Guid challengeId,
        AccountOtpPurpose purpose,
        CancellationToken ct = default)
    {
        return db.AccountOtpChallenges

            .AsNoTracking()

            .Where(x =>
                x.ChallengeId == challengeId &&
                x.Purpose == purpose)

            .Select(x => (int?)x.UserId)

            .FirstOrDefaultAsync(ct);
    }

    // =====================================================
    // GET CHALLENGE
    // =====================================================

    public Task<AccountOtpChallenge?> GetChallengeAsync(
        int userId,
        AccountOtpPurpose purpose,
        CancellationToken ct = default)
    {
        return db.AccountOtpChallenges

            .AsTracking()

            .FirstOrDefaultAsync(
                x => x.UserId == userId &&
                     x.Purpose == purpose,
                ct);
    }

    // =====================================================
    // ADD CHALLENGE
    // =====================================================

    public async Task AddChallengeAsync(
        AccountOtpChallenge challenge,
        CancellationToken ct = default)
    {
        await db.AccountOtpChallenges.AddAsync(
            challenge,
            ct);
    }

    // =====================================================
    // CHECK BEFORE SENDING EMAIL
    // =====================================================

    public async Task<bool> IsDispatchCurrentAsync(
        Guid challengeId,
        DateTime nowUtc,
        CancellationToken ct = default)
    {
        // Kiểm tra lại challenge trước khi Email Worker gửi OTP.

        var challenge = await db.AccountOtpChallenges

            .AsNoTracking()

            .Include(x => x.User)
                .ThenInclude(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)

            .Include(x => x.User)
                .ThenInclude(u => u.Patient)

            .Include(x => x.User)
                .ThenInclude(u => u.Doctor)

            .Include(x => x.User)
                .ThenInclude(u => u.StaffProfile)

            .AsSingleQuery()

            .FirstOrDefaultAsync(
                x => x.ChallengeId == challengeId &&
                     x.ConsumedAtUtc == null &&
                     x.RevokedAtUtc == null &&
                     x.ExpiresAtUtc > nowUtc &&
                     x.User.IsActive &&
                     x.User.TokenVersion ==
                         x.TokenVersionAtIssue,
                ct);

        if (challenge is null)
            return false;

        var user = challenge.User;

        var role = AccountRecoveryIdentity.GetRole(user);

        if (role is null)
            return false;

        if (challenge.ExpiresAtUtc <= DateTime.UtcNow)
            return false;

        // =====================================================
        // VERIFY EMAIL
        // =====================================================

        if (challenge.Purpose == AccountOtpPurpose.VerifyEmail)
        {
            if (AccountRecoveryIdentity
                .HasRecoveryBinding(user, role))
            {
                return false;
            }

            // Admin nhập Email riêng khi thiết lập.
            // Email nhận OTP đã được lưu trong challenge.

            if (role == "Admin")
            {
                return !string.IsNullOrWhiteSpace(
                    challenge.TargetEmail);
            }

            // Patient, Doctor và Staff phải khớp
            // Email liên hệ hiện tại.

            var currentContactEmail =
                AccountRecoveryIdentity
                    .GetContactEmail(user, role)
                    ?.Trim();

            return string.Equals(
                currentContactEmail,
                challenge.TargetEmail,
                StringComparison.Ordinal);
        }

        // =====================================================
        // RESET PASSWORD
        // =====================================================

        if (challenge.Purpose == AccountOtpPurpose.ResetPassword)
        {
            var recoveryEmail =
                AccountRecoveryIdentity
                    .GetRecoveryEmail(user, role)
                    ?.Trim();

            var verifiedAt =
                AccountRecoveryIdentity.GetVerifiedAtUtc(
                    user,
                    role);

            return verifiedAt.HasValue &&

                   !string.IsNullOrWhiteSpace(recoveryEmail) &&

                   string.Equals(
                       recoveryEmail,
                       challenge.TargetEmail,
                       StringComparison.Ordinal);
        }

        return false;
    }

    // =====================================================
    // SAVE CHANGES
    // =====================================================

    public Task SaveChangesAsync(
        CancellationToken ct = default)
    {
        return db.SaveChangesAsync(ct);
    }

    // =====================================================
    // TRANSACTION
    // =====================================================

    public async Task<T> InTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default)
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                ct);

        try
        {
            var result = await action(ct);

            await transaction.CommitAsync(ct);

            return result;
        }
        catch (Exception ex)
        {
            try
            {
                await transaction.RollbackAsync(
                    CancellationToken.None);
            }
            catch
            {
                // SQL Server có thể đã rollback
                // nếu xảy ra deadlock.
            }

            db.ChangeTracker.Clear();

            if (IsConcurrencyConflict(ex))
            {
                throw new AccountRecoveryConflictException(ex);
            }

            throw;
        }
    }

    // =====================================================
    // SQL SERVER CONFLICT
    // =====================================================

    private static bool IsConcurrencyConflict(Exception ex)
    {
        if (ex is DbUpdateConcurrencyException)
            return true;

        for (Exception? current = ex;
             current is not null;
             current = current.InnerException)
        {
            if (current is SqlException sqlException &&

                sqlException.Number is
                    1205 or 2601 or 2627)
            {
                return true;
            }
        }

        return false;
    }
}