using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Hospital.Application.AccountRecoveryOtps;
using Hospital.Application.Common;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Authorize(Roles = "Admin,Doctor,Receptionist,Pharmacist,Technician,Patient")]
public sealed class AccountRecoveryOtpController(
    IAccountRecoveryService service)
    : ControllerBase
{
    // =====================================================
    // API RESPONSE
    // =====================================================

    private ObjectResult ToActionResult<T>(
        ApiResponse<T> response)
    {
        return StatusCode(
            response.StatusCode,
            response);
    }

    // =====================================================
    // CURRENT ACTOR
    // =====================================================

    private bool TryGetCurrentActor(
        out int userId,
        out int tokenVersion)
    {
        var userIdValue =
            User.FindFirstValue(
                JwtRegisteredClaimNames.Sub)

            ?? User.FindFirstValue(
                ClaimTypes.NameIdentifier);

        var tokenVersionValue =
            User.FindFirstValue("token_version");

        var validUserId = int.TryParse(
            userIdValue,
            out userId);

        var validTokenVersion = int.TryParse(
            tokenVersionValue,
            out tokenVersion);

        return validUserId &&

               userId > 0 &&

               validTokenVersion &&

               tokenVersion >= 0;
    }

    // =====================================================
    // GET RECOVERY EMAIL STATUS
    // =====================================================

    [HttpGet("recovery-email/status")]
    public async Task<IActionResult> GetRecoveryEmailStatus(
        CancellationToken ct)
    {
        if (!TryGetCurrentActor(
                out var userId,
                out var tokenVersion))
        {
            return ToActionResult(
                ApiResponse<RecoveryEmailStatusDto>.Fail(
                    "Phiên đăng nhập không hợp lệ.",
                    401));
        }

        return ToActionResult(
            await service.GetRecoveryEmailStatusAsync(
                userId,
                tokenVersion,
                ct));
    }

    // =====================================================
    // REQUEST EMAIL VERIFICATION
    // =====================================================

    [HttpPost("verify-email/request")]
    [EnableRateLimiting("verify-email-request")]
    public async Task<IActionResult> RequestEmailVerification(
        [FromBody] RequestEmailVerificationDto dto,
        CancellationToken ct)
    {
        if (!TryGetCurrentActor(
                out var userId,
                out var tokenVersion))
        {
            return ToActionResult(
                ApiResponse<OtpRequestResultDto>.Fail(
                    "Phiên đăng nhập không hợp lệ.",
                    401));
        }

        return ToActionResult(
            await service.RequestEmailVerificationAsync(
                userId,
                tokenVersion,
                dto,
                ct));
    }

    // =====================================================
    // VERIFY RECOVERY EMAIL
    // =====================================================

    [HttpPost("verify-email/confirm")]
    [EnableRateLimiting("verify-email-confirm")]
    public async Task<IActionResult> VerifyEmail(
        [FromBody] VerifyRecoveryEmailDto dto,
        CancellationToken ct)
    {
        if (!TryGetCurrentActor(
                out var userId,
                out var tokenVersion))
        {
            return ToActionResult(
                ApiResponse<bool>.Fail(
                    "Phiên đăng nhập không hợp lệ.",
                    401));
        }

        return ToActionResult(
            await service.VerifyRecoveryEmailAsync(
                userId,
                tokenVersion,
                dto,
                ct));
    }

    // =====================================================
    // FORGOT PASSWORD - ALL ACTORS
    // =====================================================

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("forgot-password")]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordDto dto,
        CancellationToken ct)
    {
        return ToActionResult(
            await service.ForgotPasswordAsync(
                dto,
                ct));
    }

    // =====================================================
    // RESET PASSWORD - ALL ACTORS
    // =====================================================

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting("reset-password")]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordDto dto,
        CancellationToken ct)
    {
        return ToActionResult(
            await service.ResetPasswordAsync(
                dto,
                ct));
    }
}