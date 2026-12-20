using Hospital.Application.Common;

namespace Hospital.Application.Auth;

public interface IAuthService
{
    Task<AuthDto?> SignInAsync(
        SignInDto dto,
        CancellationToken ct = default);

    Task<ApiResponse<List<AdminUserDto>>> GetAllAsync(
        CancellationToken ct = default);

    Task<ApiResponse<List<string>>> GetStaffRolesAsync();

    Task<ApiResponse<AdminUserDto>> CreateAsync(
        CreateStaffUserDto dto,
        CancellationToken ct = default);

    Task<ApiResponse<AdminUserDto>> ChangeRoleAsync(
        int userId,
        ChangeStaffRoleDto dto,
        CancellationToken ct = default);

    Task<ApiResponse<AdminUserDto>> ChangeStatusAsync(
        int actorId,
        int userId,
        ChangeUserStatusDto dto,
        CancellationToken ct = default);

    Task<ApiResponse<bool>> ChangePasswordAsync(
        int userId,
        ChangePasswordDto dto,
        CancellationToken ct = default);
}