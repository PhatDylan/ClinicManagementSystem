using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.RegularExpressions;

using Hospital.Application.Auth;
using Hospital.Application.Common;
using Hospital.Application.Interfaces;

using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;

namespace Hospital.Application.StaffProfiles;

public sealed class StaffProfileService(
    IStaffProfileRepository repo,
    IPasswordHasher passwordHasher)
    : IStaffProfileService
{
    // ==================== SUPPORTED ROLES ====================

    private static readonly string[] StaffRoles =
    [
        "Admin",
        "Doctor",
        "Receptionist",
        "Pharmacist",
        "Technician"
    ];

    // =====================================================
    // GET MY PROFILE
    // =====================================================

    public async Task<ApiResponse<StaffProfileDto>>
        GetMyProfileAsync(
            int userId,
            int tokenVersion,
            CancellationToken ct = default)
    {
        var user = await repo.GetByUserIdNoTrackingAsync(
            userId, ct);

        // ==================== CHECK SESSION ====================

        if (user is null ||
            !user.IsActive ||
            user.TokenVersion != tokenVersion)
        {
            return ApiResponse<StaffProfileDto>.Fail(
                "Phiên đăng nhập không còn hợp lệ.",
                401);
        }

        // ==================== CHECK ROLE ====================

        var role = GetStaffRole(user);

        if (role is null)
        {
            return ApiResponse<StaffProfileDto>.Fail(
                "Bạn không có quyền truy cập hồ sơ nhân sự.",
                403);
        }

        // ==================== MAP PROFILE ====================

        var profile = MapProfile(user, role);

        if (profile is null)
        {
            return ApiResponse<StaffProfileDto>.Fail(
                "Tài khoản chưa được liên kết hồ sơ nhân sự.",
                404);
        }

        return ApiResponse<StaffProfileDto>.Ok(
            profile,
            "Lấy hồ sơ cá nhân thành công.");
    }

    // =====================================================
    // UPDATE MY PROFILE
    // =====================================================

    public async Task<ApiResponse<StaffProfileDto>>
        UpdateMyProfileAsync(
            int userId,
            int tokenVersion,
            UpdateStaffProfileDto dto,
            CancellationToken ct = default)
    {
        if (dto is null)
        {
            return ApiResponse<StaffProfileDto>.Fail(
                "Dữ liệu không hợp lệ.",
                400);
        }

        // ==================== NORMALIZE ====================

        var phone = Normalize(dto.Phone);

        var email = Normalize(dto.Email);

        var address = Normalize(dto.Address);

        var biography = Normalize(dto.Biography);

        // ==================== VALIDATE PHONE ====================

        if (phone is not null &&
            !Regex.IsMatch(phone, @"^\+?[0-9]{9,15}$"))
        {
            return ApiResponse<StaffProfileDto>.Fail(
                "Số điện thoại phải gồm 9 đến 15 chữ số.",
                400);
        }

        // ==================== VALIDATE EMAIL ====================

        if (email is not null &&
            (email.Length > 100 ||
             !new EmailAddressAttribute().IsValid(email)))
        {
            return ApiResponse<StaffProfileDto>.Fail(
                "Địa chỉ Email không hợp lệ.",
                400);
        }

        // ==================== VALIDATE ADDRESS ====================

        if (address is not null &&
            address.Length > 250)
        {
            return ApiResponse<StaffProfileDto>.Fail(
                "Địa chỉ tối đa 250 ký tự.",
                400);
        }

        // ==================== VALIDATE BIOGRAPHY ====================

        if (biography is not null &&
            biography.Length > 2000)
        {
            return ApiResponse<StaffProfileDto>.Fail(
                "Giới thiệu chuyên môn tối đa 2000 ký tự.",
                400);
        }

        // ==================== TRANSACTION ====================

        return await repo.InTransactionAsync(
            async token =>
            {
                var user = await repo.GetByUserIdAsync(
                    userId, token);

                // Kiểm tra lại TokenVersion bên trong transaction.

                if (user is null ||
                    !user.IsActive ||
                    user.TokenVersion != tokenVersion)
                {
                    return ApiResponse<StaffProfileDto>.Fail(
                        "Phiên đăng nhập không còn hợp lệ.",
                        401);
                }

                var role = GetStaffRole(user);

                if (role is null)
                {
                    return ApiResponse<StaffProfileDto>.Fail(
                        "Bạn không có quyền cập nhật hồ sơ này.",
                        403);
                }

                // ==================== ADMIN ====================

                if (role == "Admin")
                {
                    return ApiResponse<StaffProfileDto>.Fail(
                        "Admin không sử dụng hồ sơ liên hệ nhân sự.",
                        403);
                }

                // ==================== DOCTOR ====================

                if (role == "Doctor")
                {
                    if (user.Doctor is null)
                    {
                        return ApiResponse<StaffProfileDto>.Fail(
                            "Không tìm thấy hồ sơ bác sĩ.",
                            404);
                    }

                    if (dto.AddressSpecified)
                    {
                        return ApiResponse<StaffProfileDto>.Fail(
                            "Bác sĩ không được tự thay đổi địa chỉ.",
                            403);
                    }

                    if (!dto.BiographySpecified)
                    {
                        return ApiResponse<StaffProfileDto>.Fail(
                            "Thiếu trường giới thiệu chuyên môn.",
                            400);
                    }

                    // Chỉ cập nhật các trường được phép.

                    user.Doctor.Phone = phone;

                    user.Doctor.Email = email;

                    user.Doctor.Biography = biography;
                }

                // ==================== GENERAL STAFF ====================

                else if (role is
                    "Receptionist" or
                    "Pharmacist" or
                    "Technician")
                {
                    if (user.StaffProfile is null)
                    {
                        return ApiResponse<StaffProfileDto>.Fail(
                            "Không tìm thấy hồ sơ nhân viên.",
                            404);
                    }

                    if (dto.BiographySpecified)
                    {
                        return ApiResponse<StaffProfileDto>.Fail(
                            "Thông tin chuyên môn chỉ dành cho bác sĩ.",
                            403);
                    }

                    if (!dto.AddressSpecified)
                    {
                        return ApiResponse<StaffProfileDto>.Fail(
                            "Thiếu trường địa chỉ.",
                            400);
                    }

                    // Chỉ cập nhật các trường được phép.

                    user.StaffProfile.Phone = phone;

                    user.StaffProfile.Email = email;

                    user.StaffProfile.Address = address;
                }

                else
                {
                    return ApiResponse<StaffProfileDto>.Fail(
                        "Vai trò không được hỗ trợ.",
                        403);
                }

                await repo.SaveChangesAsync(token);

                return ApiResponse<StaffProfileDto>.Ok(
                    MapProfile(user, role)!,
                    "Cập nhật hồ sơ cá nhân thành công.");
            },
            ct);
    }

    // =====================================================
    // CHANGE PASSWORD
    // =====================================================

    public async Task<ApiResponse<bool>> ChangePasswordAsync(
        int userId,
        int tokenVersion,
        ChangePasswordDto dto,
        CancellationToken ct = default)
    {
        // ==================== VALIDATE INPUT ====================

        if (userId <= 0 || tokenVersion < 0)
        {
            return ApiResponse<bool>.Fail(
                "Phiên đăng nhập không hợp lệ.",
                401);
        }

        if (dto is null ||
            string.IsNullOrWhiteSpace(dto.CurrentPassword) ||
            string.IsNullOrWhiteSpace(dto.NewPassword) ||
            string.IsNullOrWhiteSpace(dto.ConfirmPassword))
        {
            return ApiResponse<bool>.Fail(
                "Vui lòng nhập đầy đủ thông tin mật khẩu.",
                400);
        }

        if (dto.CurrentPassword.Length > 1024)
        {
            return ApiResponse<bool>.Fail(
                "Mật khẩu hiện tại không hợp lệ.",
                400);
        }

        if (dto.NewPassword.Length < 12 ||
            dto.NewPassword.Length > 72 ||
            Encoding.UTF8.GetByteCount(dto.NewPassword) > 72)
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

        if (string.Equals(
                dto.CurrentPassword,
                dto.NewPassword,
                StringComparison.Ordinal))
        {
            return ApiResponse<bool>.Fail(
                "Mật khẩu mới phải khác mật khẩu hiện tại.",
                400);
        }

        // ==================== TRANSACTION ====================

        return await repo.InTransactionAsync(
            async token =>
            {
                var user = await repo.GetByUserIdAsync(
                    userId, token);

                // ==================== VALIDATE ACCOUNT ====================

                if (user is null ||
                    !user.IsActive ||
                    user.TokenVersion != tokenVersion)
                {
                    return ApiResponse<bool>.Fail(
                        "Phiên đăng nhập không còn hợp lệ.",
                        401);
                }

                if (GetStaffRole(user) is null)
                {
                    return ApiResponse<bool>.Fail(
                        "Tài khoản không được phép sử dụng chức năng này.",
                        403);
                }

                // ==================== VERIFY CURRENT PASSWORD ====================

                if (!VerifyPassword(
                        dto.CurrentPassword,
                        user.PasswordHash))
                {
                    return ApiResponse<bool>.Fail(
                        "Mật khẩu hiện tại không chính xác.",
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

                // ==================== UPDATE PASSWORD ====================

                user.PasswordHash =
                    passwordHasher.Hash(dto.NewPassword);

                // ==================== REVOKE OLD JWT ====================

                user.TokenVersion =
                    checked(user.TokenVersion + 1);

                await repo.SaveChangesAsync(token);

                return ApiResponse<bool>.Ok(
                    true,
                    "Đổi mật khẩu thành công. " +
                    "Vui lòng đăng nhập lại bằng mật khẩu mới.");
            },
            ct);
    }

    // =====================================================
    // GET STAFF ROLE FROM DATABASE
    // =====================================================

    private static string? GetStaffRole(User user)
    {
        // Các tài khoản nghiệp vụ hiện sử dụng một Role chính.
        // Không tự chọn Role ưu tiên nếu dữ liệu bị sai lệch.

        var roles = user.UserRoles
            .Select(x => x.Role.RoleName)
            .Distinct()
            .ToArray();

        if (roles.Length != 1)
            return null;

        return StaffRoles.Contains(roles[0])
            ? roles[0]
            : null;
    }

    // =====================================================
    // MAP PROFILE
    // =====================================================

    private static StaffProfileDto? MapProfile(
        User user,
        string role)
    {
        // ==================== ADMIN ====================

        if (role == "Admin")
        {
            return new StaffProfileDto
            {
                UserId = user.Id,

                ProfileId = null,

                Username = user.Username,

                FullName = user.Username,

                Role = role,

                IsActive = user.IsActive
            };
        }

        // ==================== DOCTOR ====================

        if (role == "Doctor")
        {
            var doctor = user.Doctor;

            if (doctor is null)
                return null;

            return new StaffProfileDto
            {
                UserId = user.Id,

                ProfileId = doctor.Id,

                Username = user.Username,

                FullName = doctor.FullName,

                Role = role,

                IsActive =
                    user.IsActive && doctor.IsActive,

                Phone = doctor.Phone,

                Email = doctor.Email,

                Address = doctor.Address,

                Specialty = doctor.Specialty,

                Qualification = doctor.Qualification,

                YearsOfExperience =
                    doctor.YearsOfExperience,

                Biography = doctor.Biography
            };
        }

        // ==================== GENERAL STAFF ====================

        if (role is
            "Receptionist" or
            "Pharmacist" or
            "Technician")
        {
            var staff = user.StaffProfile;

            if (staff is null)
                return null;

            return new StaffProfileDto
            {
                UserId = user.Id,

                ProfileId = staff.Id,

                Username = user.Username,

                FullName = staff.FullName,

                Role = role,

                IsActive = user.IsActive && staff.IsActive,

                Department = staff.Department,

                Phone = staff.Phone,

                Email = staff.Email,

                Address = staff.Address
            };
        }

        return null;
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
    // NORMALIZE STRING
    // =====================================================

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value)

            ? null

            : value.Trim();
    }
}