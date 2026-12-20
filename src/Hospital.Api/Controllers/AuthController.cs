using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Hospital.Application.Auth;
using Hospital.Application.Common;
using Hospital.Application.Patients;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(
    IAuthService authService,
    IPatientService patientService)
    : ControllerBase
{
    private ObjectResult ToActionResult<T>(
        ApiResponse<T> response)
    {
        return StatusCode(
            response.StatusCode,
            response);
    }

    private int? CurrentUserId()
    {
        var value =
            User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var id) && id > 0
            ? id
            : null;
    }

    // ==================== SIGN IN ====================

    [HttpPost("signin")]
    [AllowAnonymous]
    [EnableRateLimiting("signin")]
    public async Task<IActionResult> SignIn(
        SignInDto dto,
        CancellationToken ct)
    {
        var result = await authService.SignInAsync(dto, ct);

        if (result is null)
        {
            return ToActionResult(
                ApiResponse<AuthDto>.Fail(
                    "Sai tài khoản hoặc mật khẩu.", 401));
        }

        return ToActionResult(
            ApiResponse<AuthDto>.Ok(
                result, "Đăng nhập thành công."));
    }

    // ==================== PATIENT SIGNUP ====================

    [HttpPost("patient-signup")]
    [AllowAnonymous]
    [EnableRateLimiting("patient-signup")]
    public async Task<IActionResult> Register(
        [FromBody] PatientSignUpDto dto,
        CancellationToken ct)
    {
        return ToActionResult(
            await patientService.RegisterAsync(dto, ct));
    }

    // ==================== CHANGE PASSWORD ====================

    [HttpPut("change-password")]
    [Authorize(Roles = "Patient")]
    [EnableRateLimiting("patient-change-password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordDto dto,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await authService.ChangePasswordAsync(
                actor.Value, dto, ct));
    }

    // ==================== ADMIN TEST ====================

    [HttpGet("admin-test")]
    [Authorize(Roles = "Admin")]
    public IActionResult AdminTest()
    {
        return ToActionResult(
            ApiResponse<string>.Ok(
                "Bạn đã đăng nhập với Role Admin."));
    }

    // ==================== GET USERS ====================

    [HttpGet]
    [Authorize(Policy = "Permission:users.read")]
    public async Task<IActionResult> GetAll(
        CancellationToken ct)
    {
        return ToActionResult(
            await authService.GetAllAsync(ct));
    }

    // ==================== GET STAFF ROLES ====================

    [HttpGet("roles")]
    [Authorize(Policy = "Permission:users.read")]
    public async Task<IActionResult> GetStaffRoles()
    {
        return ToActionResult(
            await authService.GetStaffRolesAsync());
    }

    // ==================== CREATE STAFF ====================

    [HttpPost]
    [Authorize(Policy = "Permission:users.create")]
    public async Task<IActionResult> Create(
        [FromBody] CreateStaffUserDto dto,
        CancellationToken ct)
    {
        return ToActionResult(
            await authService.CreateAsync(dto, ct));
    }

    // ==================== CHANGE ROLE ====================

    [HttpPut("{id:int}/role")]
    [Authorize(Policy = "Permission:users.assign_role")]
    public async Task<IActionResult> ChangeRole(
        int id,
        [FromBody] ChangeStaffRoleDto dto,
        CancellationToken ct)
    {
        return ToActionResult(
            await authService.ChangeRoleAsync(id, dto, ct));
    }

    // ==================== CHANGE STATUS ====================

    [HttpPatch("{id:int}/status")]
    [Authorize(Policy = "Permission:users.lock")]
    public async Task<IActionResult> ChangeStatus(
        int id,
        [FromBody] ChangeUserStatusDto dto,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        return ToActionResult(
            await authService.ChangeStatusAsync(
                actor.Value, id, dto, ct));
    }
}