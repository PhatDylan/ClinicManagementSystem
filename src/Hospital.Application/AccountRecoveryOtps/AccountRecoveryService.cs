using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Security.Cryptography;

using Hospital.Application.Common;
using Hospital.Application.Interfaces;
using Hospital.Application.Patients;

using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;

namespace Hospital.Application.AccountRecoveryOtps;

public sealed class AccountRecoveryService(
    IAccountRecoveryRepository repo,
    IPasswordHasher passwordHasher,
    IAccountOtpProtector otpProtector,
    IAccountOtpEmailQueue emailQueue,
    AccountRecoveryOptions options)
    : IAccountRecoveryService
{
    // =====================================================
    // COMMON MESSAGES
    // =====================================================

    private const string GenericForgotMessage =
        "Nếu tài khoản đủ điều kiện khôi phục, " +
        "mã xác minh sẽ được gửi đến Email đã xác minh.";

    private const string InvalidOtpMessage =
        "Mã xác minh không hợp lệ, đã hết hạn " +
        "hoặc không còn hiệu lực.";

    private const string ConflictMessage =
        "Dữ liệu đang được cập nhật. Vui lòng thử lại.";

    private const string RateLimitMessage =
        "Bạn đã vượt quá giới hạn gửi hoặc xác minh OTP. " +
        "Vui lòng thử lại sau.";

    private const string InvalidSessionMessage =
        "Phiên đăng nhập không còn hợp lệ.";

    // =====================================================
    // GET RECOVERY EMAIL STATUS
    // =====================================================

    public async Task<ApiResponse<RecoveryEmailStatusDto>>
        GetRecoveryEmailStatusAsync(
            int userId,
            int tokenVersion,
            CancellationToken ct = default)
    {
        var user = await repo.GetActiveUserAsync(
            userId, ct);

        if (!IsSessionValid(user, tokenVersion))
        {
            return ApiResponse<RecoveryEmailStatusDto>.Fail(
                InvalidSessionMessage, 401);
        }

        var role = AccountRecoveryIdentity.GetRole(user!)!;

        var contactEmail = NormalizeEmail(
            AccountRecoveryIdentity.GetContactEmail(
                user!, role));

        var recoveryEmail = GetVerifiedRecoveryEmail(
            user!, role);

        var isVerified = recoveryEmail is not null;

        var result = new RecoveryEmailStatusDto
        {
            HasContactEmail = contactEmail is not null,

            IsVerified = isVerified,

            MaskedRecoveryEmail = isVerified
                ? MaskEmail(recoveryEmail!)
                : null,

            VerifiedAtUtc = isVerified
                ? AccountRecoveryIdentity.GetVerifiedAtUtc(
                    user!, role)
                : null,

            CanEnterRecoveryEmail =
                role == "Admin" &&
                !AccountRecoveryIdentity.HasRecoveryBinding(
                    user!, role)
        };

        return ApiResponse<RecoveryEmailStatusDto>.Ok(
            result,
            "Lấy trạng thái Email khôi phục thành công.");
    }

    // =====================================================
    // REQUEST EMAIL VERIFICATION
    // =====================================================

    public async Task<ApiResponse<OtpRequestResultDto>>
        RequestEmailVerificationAsync(
            int userId,
            int tokenVersion,
            RequestEmailVerificationDto dto,
            CancellationToken ct = default)
    {
        if (userId <= 0 || tokenVersion < 0)
        {
            return ApiResponse<OtpRequestResultDto>.Fail(
                InvalidSessionMessage, 401);
        }

        if (dto is null ||
            string.IsNullOrWhiteSpace(dto.CurrentPassword) ||
            dto.CurrentPassword.Length > 1024)
        {
            return ApiResponse<OtpRequestResultDto>.Fail(
                "Vui lòng nhập mật khẩu hiện tại.",
                400);
        }

        VerificationRequestOutcome result;

        try
        {
            result = await repo.InTransactionAsync(
                async token =>
                {
                    var user = await repo.GetActiveUserAsync(
                        userId, token);

                    if (!IsSessionValid(user, tokenVersion))
                    {
                        return new VerificationRequestOutcome(
                            401,
                            InvalidSessionMessage);
                    }

                    var role = AccountRecoveryIdentity
                        .GetRole(user!)!;

                    // ==================== VERIFY PASSWORD ====================

                    if (!VerifyPassword(
                            dto.CurrentPassword,
                            user!.PasswordHash))
                    {
                        return new VerificationRequestOutcome(
                            400,
                            "Mật khẩu hiện tại không chính xác.");
                    }

                    // ==================== EXISTING RECOVERY EMAIL ====================

                    if (AccountRecoveryIdentity
                        .HasRecoveryBinding(user, role))
                    {
                        return new VerificationRequestOutcome(
                            409,
                            "Tài khoản đã thiết lập Email khôi phục. " +
                            "Vui lòng liên hệ người quản trị " +
                            "nếu cần hỗ trợ.");
                    }

                    string? targetEmail;

                    // ==================== ADMIN ====================

                    if (role == "Admin")
                    {
                        targetEmail = NormalizeEmail(
                            dto.RecoveryEmail);

                        if (targetEmail is null)
                        {
                            return new VerificationRequestOutcome(
                                400,
                                "Vui lòng nhập Email khôi phục hợp lệ.");
                        }
                    }

                    // ==================== OTHER ACTORS ====================

                    else
                    {
                        // Không cho phép Frontend tự chỉ định
                        // Email nhận OTP đối với các Role còn lại.

                        if (dto.RecoveryEmail is not null)
                        {
                            return new VerificationRequestOutcome(
                                400,
                                "Email xác minh phải lấy từ hồ sơ cá nhân.");
                        }

                        targetEmail = NormalizeEmail(
                            AccountRecoveryIdentity.GetContactEmail(
                                user, role));

                        if (targetEmail is null)
                        {
                            var message = role == "Patient"

                                ? "Hồ sơ chưa có Email hợp lệ. " +
                                  "Vui lòng liên hệ lễ tân để cập nhật."

                                : "Hồ sơ chưa có Email hợp lệ. " +
                                  "Vui lòng cập nhật Email liên hệ trước.";

                            return new VerificationRequestOutcome(
                                400,
                                message);
                        }
                    }

                    // ==================== ISSUE OTP ====================

                    var job = await IssueOtpAsync(
                        user,
                        targetEmail,
                        AccountOtpPurpose.VerifyEmail,
                        token);

                    if (job is null)
                    {
                        return new VerificationRequestOutcome(
                            429,
                            RateLimitMessage);
                    }

                    return new VerificationRequestOutcome(
                        200,
                        "Yêu cầu gửi mã xác minh đã được tiếp nhận.",
                        job);
                },
                ct);
        }
        catch (AccountRecoveryConflictException)
        {
            return ApiResponse<OtpRequestResultDto>.Fail(
                ConflictMessage, 409);
        }

        if (result.Job is null)
        {
            return ApiResponse<OtpRequestResultDto>.Fail(
                result.Message,
                result.StatusCode);
        }

        // Chỉ gửi Email sau khi transaction đã commit.

        if (!emailQueue.TryEnqueue(result.Job))
        {
            return ApiResponse<OtpRequestResultDto>.Fail(
                "Hệ thống gửi Email đang bận. " +
                "Vui lòng thử lại sau thời gian chờ gửi mã.",
                503);
        }

        return ApiResponse<OtpRequestResultDto>.Ok(
            BuildRequestResult(result.Job.ChallengeId),
            result.Message);
    }

    // =====================================================
    // VERIFY RECOVERY EMAIL
    // =====================================================

    public async Task<ApiResponse<bool>>
        VerifyRecoveryEmailAsync(
            int userId,
            int tokenVersion,
            VerifyRecoveryEmailDto dto,
            CancellationToken ct = default)
    {
        if (userId <= 0 || tokenVersion < 0)
        {
            return ApiResponse<bool>.Fail(
                InvalidSessionMessage,
                401);
        }

        if (dto is null ||
            dto.ChallengeId == Guid.Empty ||
            !IsOtpFormatValid(dto.OtpCode))
        {
            return ApiResponse<bool>.Fail(
                InvalidOtpMessage,
                400);
        }

        try
        {
            return await repo.InTransactionAsync(
                async token =>
                {
                    var user = await repo.GetActiveUserAsync(
                        userId, token);

                    if (!IsSessionValid(user, tokenVersion))
                    {
                        return ApiResponse<bool>.Fail(
                            InvalidSessionMessage,
                            401);
                    }

                    var role = AccountRecoveryIdentity
                        .GetRole(user!)!;

                    if (AccountRecoveryIdentity
                        .HasRecoveryBinding(user!, role))
                    {
                        return ApiResponse<bool>.Fail(
                            "Tài khoản đã thiết lập Email khôi phục.",
                            409);
                    }

                    // ==================== GET CHALLENGE ====================

                    var challenge = await repo.GetChallengeAsync(
                        user!.Id,
                        AccountOtpPurpose.VerifyEmail,
                        token);

                    if (challenge is null)
                    {
                        return ApiResponse<bool>.Fail(
                            InvalidOtpMessage,
                            400);
                    }

                    // Admin xác minh Email đã lưu trong challenge.
                    // Các Role khác phải khớp Email liên hệ hiện tại.

                    var targetEmail = role == "Admin"

                        ? NormalizeEmail(challenge.TargetEmail)

                        : NormalizeEmail(
                            AccountRecoveryIdentity
                                .GetContactEmail(user, role));

                    if (targetEmail is null)
                    {
                        return ApiResponse<bool>.Fail(
                            InvalidOtpMessage,
                            400);
                    }

                    var now = DateTime.UtcNow;

                    if (!IsChallengeValid(
                            challenge,
                            user,
                            dto.ChallengeId,
                            AccountOtpPurpose.VerifyEmail,
                            targetEmail,
                            now))
                    {
                        return ApiResponse<bool>.Fail(
                            InvalidOtpMessage,
                            400);
                    }

                    // ==================== CHECK OTP ====================

                    var otpValid = await CheckOtpAsync(
                        challenge,
                        dto.OtpCode,
                        now,
                        token);

                    if (!otpValid)
                    {
                        return ApiResponse<bool>.Fail(
                            InvalidOtpMessage,
                            400);
                    }

                    var verifiedAt = DateTime.UtcNow;

                    if (challenge.ExpiresAtUtc <= verifiedAt)
                    {
                        return ApiResponse<bool>.Fail(
                            InvalidOtpMessage,
                            400);
                    }

                    // ==================== BIND RECOVERY EMAIL ====================

                    AccountRecoveryIdentity.BindVerifiedEmail(
                        user,
                        role,
                        challenge.TargetEmail,
                        verifiedAt);

                    // ==================== CONSUME OTP ====================

                    challenge.ConsumedAtUtc = verifiedAt;

                    await repo.SaveChangesAsync(token);

                    return ApiResponse<bool>.Ok(
                        true,
                        "Xác minh Email khôi phục thành công.");
                },
                ct);
        }
        catch (AccountRecoveryConflictException)
        {
            return ApiResponse<bool>.Fail(
                ConflictMessage,
                409);
        }
    }

    // =====================================================
    // FORGOT PASSWORD - ALL ACTORS
    // =====================================================

    public async Task<ApiResponse<OtpRequestResultDto>>
        ForgotPasswordAsync(
            ForgotPasswordDto dto,
            CancellationToken ct = default)
    {
        var stopwatch = Stopwatch.StartNew();

        // Phản hồi giả để tránh tiết lộ tài khoản.

        var responseChallengeId = Guid.NewGuid();

        var username = dto?.Username?.Trim() ?? "";

        try
        {
            if (username.Length is >= 3 and <= 100)
            {
                var userId =
                    await repo.FindEligibleUserIdByUsernameAsync(
                        username,
                        ct);

                if (userId.HasValue)
                {
                    var job = await repo.InTransactionAsync(
                        async token =>
                        {
                            var user =
                                await repo.GetActiveUserAsync(
                                    userId.Value,
                                    token);

                            if (user is null)
                                return null;

                            var role = AccountRecoveryIdentity
                                .GetRole(user);

                            if (role is null)
                                return null;

                            // Không gửi OTP tới Email liên hệ
                            // chưa được xác minh.

                            var recoveryEmail =
                                GetVerifiedRecoveryEmail(
                                    user,
                                    role);

                            if (recoveryEmail is null)
                                return null;

                            return await IssueOtpAsync(
                                user,
                                recoveryEmail,
                                AccountOtpPurpose.ResetPassword,
                                token);
                        },
                        ct);

                    if (job is not null &&
                        emailQueue.TryEnqueue(job))
                    {
                        responseChallengeId =
                            job.ChallengeId;
                    }
                }
            }
        }
        catch (AccountRecoveryConflictException)
        {
            // Không tiết lộ trạng thái tài khoản.
        }

        // ==================== TIMING MITIGATION ====================

        var minimumDuration =
            TimeSpan.FromMilliseconds(
                350 + RandomNumberGenerator.GetInt32(0, 101));

        var remaining =
            minimumDuration - stopwatch.Elapsed;

        if (remaining > TimeSpan.Zero)
        {
            await Task.Delay(remaining, ct);
        }

        return ApiResponse<OtpRequestResultDto>.Ok(
            BuildRequestResult(responseChallengeId),
            GenericForgotMessage);
    }

    // =====================================================
    // RESET PASSWORD - ALL ACTORS
    // =====================================================

    public async Task<ApiResponse<bool>>
        ResetPasswordAsync(
            ResetPasswordDto dto,
            CancellationToken ct = default)
    {
        if (dto is null ||
            dto.ChallengeId == Guid.Empty ||
            !IsOtpFormatValid(dto.OtpCode))
        {
            return ApiResponse<bool>.Fail(
                InvalidOtpMessage,
                400);
        }

        // ==================== VALIDATE PASSWORD ====================

        if (string.IsNullOrWhiteSpace(dto.NewPassword) ||
            !new PatientPasswordAttribute()
                .IsValid(dto.NewPassword))
        {
            return ApiResponse<bool>.Fail(
                "Mật khẩu mới phải có ít nhất 12 ký tự " +
                "và không vượt quá 72 byte UTF-8.",
                400);
        }

        if (!string.Equals(
                dto.NewPassword,
                dto.ConfirmPassword,
                StringComparison.Ordinal))
        {
            return ApiResponse<bool>.Fail(
                "Xác nhận mật khẩu mới không khớp.",
                400);
        }

        // ==================== FIND CHALLENGE OWNER ====================

        var userId = await repo.FindChallengeUserIdAsync(
            dto.ChallengeId,
            AccountOtpPurpose.ResetPassword,
            ct);

        if (!userId.HasValue)
        {
            return ApiResponse<bool>.Fail(
                InvalidOtpMessage,
                400);
        }

        try
        {
            return await repo.InTransactionAsync(
                async token =>
                {
                    var user = await repo.GetActiveUserAsync(
                        userId.Value,
                        token);

                    if (user is null)
                    {
                        return ApiResponse<bool>.Fail(
                            InvalidOtpMessage,
                            400);
                    }

                    var role =
                        AccountRecoveryIdentity.GetRole(user);

                    if (role is null)
                    {
                        return ApiResponse<bool>.Fail(
                            InvalidOtpMessage,
                            400);
                    }

                    var recoveryEmail =
                        GetVerifiedRecoveryEmail(
                            user,
                            role);

                    if (recoveryEmail is null)
                    {
                        return ApiResponse<bool>.Fail(
                            InvalidOtpMessage,
                            400);
                    }

                    // ==================== GET CHALLENGE ====================

                    var challenge = await repo.GetChallengeAsync(
                        user.Id,
                        AccountOtpPurpose.ResetPassword,
                        token);

                    var now = DateTime.UtcNow;

                    if (!IsChallengeValid(
                            challenge,
                            user,
                            dto.ChallengeId,
                            AccountOtpPurpose.ResetPassword,
                            recoveryEmail,
                            now))
                    {
                        return ApiResponse<bool>.Fail(
                            InvalidOtpMessage,
                            400);
                    }

                    // ==================== VERIFY OTP ====================

                    var otpValid = await CheckOtpAsync(
                        challenge!,
                        dto.OtpCode,
                        now,
                        token);

                    if (!otpValid)
                    {
                        return ApiResponse<bool>.Fail(
                            InvalidOtpMessage,
                            400);
                    }

                    // ==================== CHECK NEW PASSWORD ====================

                    if (VerifyPassword(
                            dto.NewPassword,
                            user.PasswordHash))
                    {
                        return ApiResponse<bool>.Fail(
                            "Mật khẩu mới phải khác mật khẩu hiện tại.",
                            400);
                    }

                    // ==================== HASH NEW PASSWORD ====================

                    var newHash = passwordHasher.Hash(
                        dto.NewPassword);

                    // Kiểm tra lại hạn OTP sau khi hash.

                    var completedAt = DateTime.UtcNow;

                    if (challenge!.ExpiresAtUtc <= completedAt)
                    {
                        return ApiResponse<bool>.Fail(
                            InvalidOtpMessage,
                            400);
                    }

                    // ==================== UPDATE PASSWORD ====================

                    user.PasswordHash = newHash;

                    // ==================== REVOKE OLD JWT ====================

                    user.TokenVersion =
                        checked(user.TokenVersion + 1);

                    // ==================== CONSUME OTP ====================

                    challenge.ConsumedAtUtc = completedAt;

                    // Lưu mật khẩu, TokenVersion và OTP
                    // trong cùng một transaction.

                    await repo.SaveChangesAsync(token);

                    return ApiResponse<bool>.Ok(
                        true,
                        "Đặt lại mật khẩu thành công. " +
                        "Vui lòng đăng nhập lại.");
                },
                ct);
        }
        catch (AccountRecoveryConflictException)
        {
            return ApiResponse<bool>.Fail(
                InvalidOtpMessage,
                400);
        }
    }

    // =====================================================
    // ISSUE OTP
    // =====================================================

    private async Task<AccountOtpEmailJob?> IssueOtpAsync(
        User user,
        string targetEmail,
        AccountOtpPurpose purpose,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var challenge = await repo.GetChallengeAsync(
            user.Id,
            purpose,
            ct);

        var isNew = challenge is null;

        challenge ??= new AccountOtpChallenge
        {
            UserId = user.Id,

            Purpose = purpose,

            SendCount = 0,

            SendWindowStartedAtUtc = now,

            FailedAttempts = 0,

            AttemptWindowStartedAtUtc = now
        };

        // ==================== REFRESH WINDOWS ====================

        RefreshSendWindow(challenge, now);

        RefreshAttemptWindow(challenge, now);

        // ==================== FAILED ATTEMPTS LIMIT ====================

        if (challenge.FailedAttempts >=
            options.MaxVerifyAttempts)
        {
            return null;
        }

        // ==================== SEND LIMIT ====================

        if (challenge.SendCount >=
            options.MaxSendAttempts)
        {
            return null;
        }

        // ==================== RESEND COOLDOWN ====================

        if (!isNew &&
            now < challenge.LastSentAtUtc.AddSeconds(
                options.ResendCooldownSeconds))
        {
            return null;
        }

        // ==================== GENERATE OTP ====================

        var otpCode = otpProtector.GenerateCode();

        var challengeId = Guid.NewGuid();

        var expiresAtUtc = now.AddMinutes(
            options.OtpExpirationMinutes);

        var otpMac = otpProtector.ComputeMac(
            challengeId,
            user.Id,
            purpose,
            user.TokenVersion,
            otpCode);

        // ==================== UPDATE CHALLENGE ====================

        challenge.ChallengeId = challengeId;

        challenge.TargetEmail = targetEmail;

        challenge.OtpMac = otpMac;

        challenge.TokenVersionAtIssue =
            user.TokenVersion;

        challenge.CreatedAtUtc = now;

        challenge.ExpiresAtUtc = expiresAtUtc;

        challenge.ConsumedAtUtc = null;

        challenge.RevokedAtUtc = null;

        challenge.LastSentAtUtc = now;

        challenge.SendCount++;

        // Không reset FailedAttempts khi gửi lại OTP.

        if (isNew)
        {
            await repo.AddChallengeAsync(
                challenge,
                ct);
        }

        await repo.SaveChangesAsync(ct);

        return new AccountOtpEmailJob
        {
            ChallengeId = challengeId,

            RecipientEmail = targetEmail,

            RecipientName = GetRecipientName(user),

            OtpCode = otpCode,

            Purpose = purpose,

            ExpiresAtUtc = expiresAtUtc
        };
    }

    // =====================================================
    // CHECK SESSION
    // =====================================================

    private static bool IsSessionValid(
        User? user,
        int tokenVersion)
    {
        return user is not null &&

               tokenVersion >= 0 &&

               user.IsActive &&

               user.TokenVersion == tokenVersion &&

               AccountRecoveryIdentity.GetRole(user)
                   is not null;
    }

    // =====================================================
    // CHECK CHALLENGE VALIDITY
    // =====================================================

    private static bool IsChallengeValid(
        AccountOtpChallenge? challenge,
        User user,
        Guid challengeId,
        AccountOtpPurpose purpose,
        string targetEmail,
        DateTime now)
    {
        if (challenge is null)
            return false;

        if (challenge.ChallengeId != challengeId)
            return false;

        if (challenge.UserId != user.Id)
            return false;

        if (challenge.Purpose != purpose)
            return false;

        if (challenge.TokenVersionAtIssue !=
            user.TokenVersion)
        {
            return false;
        }

        if (!string.Equals(
                challenge.TargetEmail,
                targetEmail,
                StringComparison.Ordinal))
        {
            return false;
        }

        if (challenge.ConsumedAtUtc.HasValue ||
            challenge.RevokedAtUtc.HasValue)
        {
            return false;
        }

        if (challenge.ExpiresAtUtc <= now)
            return false;

        return true;
    }

    // =====================================================
    // CHECK OTP CODE
    // =====================================================

    private async Task<bool> CheckOtpAsync(
        AccountOtpChallenge challenge,
        string otpCode,
        DateTime now,
        CancellationToken ct)
    {
        RefreshAttemptWindow(challenge, now);

        // ==================== ATTEMPT LIMIT ====================

        if (challenge.FailedAttempts >=
            options.MaxVerifyAttempts)
        {
            challenge.RevokedAtUtc ??= now;

            await repo.SaveChangesAsync(ct);

            return false;
        }

        // ==================== HMAC VERIFICATION ====================

        var valid = otpProtector.Verify(
            challenge.ChallengeId,
            challenge.UserId,
            challenge.Purpose,
            challenge.TokenVersionAtIssue,
            otpCode,
            challenge.OtpMac);

        if (valid)
            return true;

        // ==================== FAILED OTP ====================

        challenge.FailedAttempts++;

        if (challenge.FailedAttempts >=
            options.MaxVerifyAttempts)
        {
            challenge.RevokedAtUtc = now;
        }

        await repo.SaveChangesAsync(ct);

        return false;
    }

    // =====================================================
    // REFRESH SEND WINDOW
    // =====================================================

    private void RefreshSendWindow(
        AccountOtpChallenge challenge,
        DateTime now)
    {
        if (now >= challenge.SendWindowStartedAtUtc
                .AddMinutes(options.SendWindowMinutes))
        {
            challenge.SendCount = 0;

            challenge.SendWindowStartedAtUtc = now;
        }
    }

    // =====================================================
    // REFRESH ATTEMPT WINDOW
    // =====================================================

    private void RefreshAttemptWindow(
        AccountOtpChallenge challenge,
        DateTime now)
    {
        if (now >= challenge.AttemptWindowStartedAtUtc
                .AddMinutes(options.VerifyWindowMinutes))
        {
            challenge.FailedAttempts = 0;

            challenge.AttemptWindowStartedAtUtc = now;
        }
    }

    // =====================================================
    // PASSWORD HELPER
    // =====================================================

    private bool VerifyPassword(
        string password,
        string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(passwordHash))
        {
            return false;
        }

        try
        {
            return passwordHasher.Verify(
                password,
                passwordHash);
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    // =====================================================
    // OTP FORMAT
    // =====================================================

    private static bool IsOtpFormatValid(string? code)
    {
        return code is not null &&

               code.Length == 6 &&

               code.All(c => c is >= '0' and <= '9');
    }

    // =====================================================
    // EMAIL VALIDATION
    // =====================================================

    private static string? NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        var value = email.Trim();

        if (value.Length > 100)
            return null;

        if (!new EmailAddressAttribute().IsValid(value))
            return null;

        return value;
    }

    // =====================================================
    // GET VERIFIED RECOVERY EMAIL
    // =====================================================

    private static string? GetVerifiedRecoveryEmail(
        User user,
        string role)
    {
        var verifiedAt =
            AccountRecoveryIdentity.GetVerifiedAtUtc(
                user,
                role);

        if (!verifiedAt.HasValue)
            return null;

        return NormalizeEmail(
            AccountRecoveryIdentity.GetRecoveryEmail(
                user,
                role));
    }

    // =====================================================
    // MASK EMAIL
    // =====================================================

    private static string MaskEmail(string email)
    {
        var separator = email.LastIndexOf('@');

        if (separator <= 0)
            return "••••";

        var localPart = email[..separator];

        var domainPart = email[(separator + 1)..];

        var visiblePart = localPart.Length >= 3

            ? localPart[..2]

            : localPart[..1];

        return $"{visiblePart}••••@{domainPart}";
    }

    // =====================================================
    // BUILD REQUEST RESULT
    // =====================================================

    private OtpRequestResultDto BuildRequestResult(
        Guid challengeId)
    {
        return new OtpRequestResultDto
        {
            ChallengeId = challengeId,

            ExpiresInSeconds =
                options.OtpExpirationMinutes * 60,

            ResendAfterSeconds =
                options.ResendCooldownSeconds
        };
    }

    // =====================================================
    // GET RECIPIENT DISPLAY NAME
    // =====================================================

    private static string GetRecipientName(User user)
    {
        var role = AccountRecoveryIdentity.GetRole(user);

        var fullName = role switch
        {
            "Patient" =>
                user.Patient?.FullName,

            "Doctor" =>
                user.Doctor?.FullName,

            "Receptionist" or
            "Pharmacist" or
            "Technician" =>
                user.StaffProfile?.FullName,

            "Admin" =>
                user.StaffProfile?.FullName,

            _ => null
        };

        if (!string.IsNullOrWhiteSpace(fullName))
        {
            return fullName.Trim();
        }

        // Admin có thể không có StaffProfile.

        if (role == "Admin")
        {
            return "Quản trị viên";
        }

        return string.IsNullOrWhiteSpace(user.Username)
            ? "Quý khách"
            : user.Username.Trim();
    }

    // =====================================================
    // INTERNAL MODEL
    // =====================================================

    private sealed record VerificationRequestOutcome(
        int StatusCode,
        string Message,
        AccountOtpEmailJob? Job = null);
}