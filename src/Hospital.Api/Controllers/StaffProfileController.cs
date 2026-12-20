using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Hospital.Application.Auth;
using Hospital.Application.Common;
using Hospital.Application.StaffProfiles;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/staff-profile")]
[Authorize(Roles = "Admin,Doctor,Receptionist,Pharmacist,Technician")]
public sealed class StaffProfileController(
    IStaffProfileService service)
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
    // GET MY PROFILE
    // =====================================================

    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile(
        CancellationToken ct)
    {
        if (!TryGetCurrentActor(
                out var userId,
                out var tokenVersion))
        {
            return ToActionResult(
                ApiResponse<StaffProfileDto>.Fail(
                    "Phiên đăng nhập không hợp lệ.",
                    401));
        }

        return ToActionResult(
            await service.GetMyProfileAsync(
                userId,
                tokenVersion,
                ct));
    }

    // =====================================================
    // UPDATE MY PROFILE
    // =====================================================

    [HttpPut("me")]
    [Authorize(Roles = "Doctor,Receptionist,Pharmacist,Technician")]
    public async Task<IActionResult> UpdateMyProfile(
        [FromBody] UpdateStaffProfileDto dto,
        CancellationToken ct)
    {
        if (!TryGetCurrentActor(
                out var userId,
                out var tokenVersion))
        {
            return ToActionResult(
                ApiResponse<StaffProfileDto>.Fail(
                    "Phiên đăng nhập không hợp lệ.",
                    401));
        }

        return ToActionResult(
            await service.UpdateMyProfileAsync(
                userId,
                tokenVersion,
                dto,
                ct));
    }

    // =====================================================
    // CHANGE PASSWORD
    // =====================================================

    [HttpPut("change-password")]
    [EnableRateLimiting("patient-change-password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordDto dto,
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
            await service.ChangePasswordAsync(
                userId,
                tokenVersion,
                dto,
                ct));
    }
}