using Hospital.Application.Auth;
using Hospital.Application.Common;

namespace Hospital.Application.StaffProfiles;

public interface IStaffProfileService
{
    // ==================== GET MY PROFILE ====================

    Task<ApiResponse<StaffProfileDto>> GetMyProfileAsync(
        int userId,
        int tokenVersion,
        CancellationToken ct = default);

    // ==================== UPDATE MY PROFILE ====================

    Task<ApiResponse<StaffProfileDto>> UpdateMyProfileAsync(
        int userId,
        int tokenVersion,
        UpdateStaffProfileDto dto,
        CancellationToken ct = default);

    // ==================== CHANGE MY PASSWORD ====================

    Task<ApiResponse<bool>> ChangePasswordAsync(
        int userId,
        int tokenVersion,
        ChangePasswordDto dto,
        CancellationToken ct = default);
}