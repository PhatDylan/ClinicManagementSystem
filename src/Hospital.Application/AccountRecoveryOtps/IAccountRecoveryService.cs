using Hospital.Application.Common;

namespace Hospital.Application.AccountRecoveryOtps;

public interface IAccountRecoveryService
{
    Task<ApiResponse<RecoveryEmailStatusDto>>
        GetRecoveryEmailStatusAsync(
            int userId,
            int tokenVersion,
            CancellationToken ct = default);

    Task<ApiResponse<OtpRequestResultDto>>
        RequestEmailVerificationAsync(
            int userId,
            int tokenVersion,
            RequestEmailVerificationDto dto,
            CancellationToken ct = default);

    Task<ApiResponse<bool>>
        VerifyRecoveryEmailAsync(
            int userId,
            int tokenVersion,
            VerifyRecoveryEmailDto dto,
            CancellationToken ct = default);

    Task<ApiResponse<OtpRequestResultDto>>
        ForgotPasswordAsync(
            ForgotPasswordDto dto,
            CancellationToken ct = default);

    Task<ApiResponse<bool>>
        ResetPasswordAsync(
            ResetPasswordDto dto,
            CancellationToken ct = default);
}