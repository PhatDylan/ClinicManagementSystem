using System.Text;

using Hospital.Application.Common;
using Hospital.Application.Interfaces;
using Hospital.Application.Users;

using Hospital.Domain.Interfaces;
using Hospital.Domain.Entities;

namespace Hospital.Application.Auth;

public sealed class AuthService(
    IUserRepository userRepo,
    IAuthRepository authRepo,
    IPasswordHasher passwordHasher,
    IJwtService jwtService,
    IUserManagementService userManagementService)
    : IAuthService
{
    // ==================== SIGN IN ====================

    public async Task<AuthDto?> SignInAsync(
        SignInDto dto,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) ||
            string.IsNullOrWhiteSpace(dto.Password))
        {
            return null;
        }

        var username = dto.Username.Trim();

        var user = await userRepo.GetByUsernameAsync(
            username, ct);

        if (user is null || !user.IsActive)
            return null;

        if (!VerifyPassword(
                dto.Password,
                user.PasswordHash))
        {
            return null;
        }

        var roles = user.UserRoles
            .Select(ur => ur.Role.RoleName)
            .Distinct()
            .ToArray();

        if (roles.Length == 0)
            return null;

        var permissions = user.UserRoles
            .SelectMany(ur => ur.Role.RolePermissions)
            .Select(rp => rp.Permission.PermissionName)
            .Distinct()
            .ToArray();

        // JWT chứa TokenVersion hiện tại.

        var token = jwtService.GenerateToken(
            user.Id,
            user.Username,
            roles,
            user.TokenVersion);

        return new AuthDto(
            user.Id,
            user.Username,
            roles,
            permissions,
            token);
    }

    // ==================== CHANGE PASSWORD ====================

    public async Task<ApiResponse<bool>> ChangePasswordAsync(
        int userId,
        ChangePasswordDto dto,
        CancellationToken ct = default)
    {
        if (userId <= 0)
        {
            return ApiResponse<bool>.Fail(
                "Tài khoản không hợp lệ.", 401);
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
                "Mật khẩu hiện tại không hợp lệ.", 400);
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
                "Xác nhận mật khẩu mới không khớp.", 400);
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

        return await authRepo.InTransactionAsync(
            async token =>
            {
                var user = await authRepo.GetByIdAsync(
                    userId, token);

                if (user is null || !user.IsActive)
                {
                    return ApiResponse<bool>.Fail(
                        "Tài khoản không tồn tại hoặc đã bị khóa.",
                        401);
                }

                if (!user.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Patient"))
                {
                    return ApiResponse<bool>.Fail(
                        "Tài khoản không được phép sử dụng chức năng này.",
                        403);
                }

                if (!VerifyPassword(
                        dto.CurrentPassword,
                        user.PasswordHash))
                {
                    return ApiResponse<bool>.Fail(
                        "Mật khẩu hiện tại không chính xác.",
                        400);
                }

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

                // ==================== REVOKE OLD TOKENS ====================

                user.TokenVersion =
                    checked(user.TokenVersion + 1);

                await authRepo.SaveChangesAsync(token);

                return ApiResponse<bool>.Ok(
                    true,
                    "Đổi mật khẩu thành công. " +
                    "Vui lòng đăng nhập lại bằng mật khẩu mới.");
            },
            ct);
    }

    // ==================== STAFF ROLES ====================

    private static readonly string[] StaffRoles =
    [
        "Receptionist",
        "Doctor",
        "Technician",
        "Pharmacist"
    ];

    private static readonly string[] GeneralStaffRoles =
    [
        "Receptionist",
        "Technician",
        "Pharmacist"
    ];

    // ==================== MAP USER ====================

    private static AdminUserDto Map(User u)
    {
        return new AdminUserDto
        {
            Id = u.Id,

            Username = u.Username,

            FullName = u.Doctor?.FullName
                       ?? u.StaffProfile?.FullName
                       ?? u.Patient?.FullName,

            Email = u.Doctor?.Email
                    ?? u.StaffProfile?.Email
                    ?? u.Patient?.Email,

            Phone = u.Doctor?.Phone
                    ?? u.StaffProfile?.Phone
                    ?? u.Patient?.Phone,

            DoctorId = u.Doctor?.Id,

            IsActive = u.IsActive,

            CreatedAt = u.CreatedAt,

            Roles = u.UserRoles
                .Select(ur => ur.Role.RoleName)
                .ToList()
        };
    }

    // ==================== GET ALL ====================

    public async Task<ApiResponse<List<AdminUserDto>>> GetAllAsync(
        CancellationToken ct = default)
    {
        var users = await authRepo.GetAllAsync(ct);

        return ApiResponse<List<AdminUserDto>>.Ok(
            users.Select(Map).ToList(),
            "Lấy danh sách tài khoản thành công.");
    }

    // ==================== GET STAFF ROLES ====================

    public Task<ApiResponse<List<string>>> GetStaffRolesAsync()
    {
        return Task.FromResult(
            ApiResponse<List<string>>.Ok(
                StaffRoles.ToList()));
    }

    // ==================== CREATE STAFF ====================

    public async Task<ApiResponse<AdminUserDto>> CreateAsync(
        CreateStaffUserDto dto,
        CancellationToken ct = default)
    {
        if (dto is null)
        {
            return ApiResponse<AdminUserDto>.Fail(
                "Dữ liệu không hợp lệ.", 400);
        }

        var result = await userManagementService.CreateAsync(
            new CreateUserDto
            {
                Username = dto.Username,
                Password = dto.Password,
                FullName = dto.FullName,
                Phone = dto.Phone,
                Email = dto.Email,
                RoleName = dto.Role,
                DoctorId = dto.DoctorId
            },
            ct);

        if (!result.Success || result.Data is null)
        {
            return ApiResponse<AdminUserDto>.Fail(
                result.Message ?? "Không thể tạo tài khoản.",
                result.StatusCode);
        }

        var created = await authRepo.GetByIdNoTrackingAsync(
            result.Data.Id, ct);

        if (created is null)
        {
            throw new InvalidOperationException(
                "Không tìm thấy tài khoản vừa tạo.");
        }

        return ApiResponse<AdminUserDto>.Ok(
            Map(created),
            result.Message);
    }

    // ==================== CHANGE ROLE ====================

    public async Task<ApiResponse<AdminUserDto>> ChangeRoleAsync(
        int userId,
        ChangeStaffRoleDto dto,
        CancellationToken ct = default)
    {
        if (!GeneralStaffRoles.Contains(dto.Role))
        {
            return ApiResponse<AdminUserDto>.Fail(
                "Chỉ được đổi giữa Receptionist, Technician và Pharmacist.",
                400);
        }

        var result = await authRepo.InTransactionAsync(
            async token =>
            {
                var user = await authRepo.GetByIdAsync(
                    userId, token);

                if (user is null)
                    return 404;

                if (user.Doctor is not null ||
                    user.Patient is not null ||
                    user.StaffProfile is null ||
                    user.UserRoles.Count != 1 ||
                    user.UserRoles.Any(ur =>
                        !GeneralStaffRoles.Contains(
                            ur.Role.RoleName)))
                {
                    return 403;
                }

                var role = await authRepo.GetRoleByNameAsync(
                    dto.Role, token);

                if (role is null)
                    return 400;

                if (user.UserRoles.Single().RoleId == role.Id)
                    return 200;

                await authRepo.RemoveUserRolesAsync(
                    userId, token);

                await authRepo.SaveChangesAsync(token);

                await authRepo.AddUserRoleAsync(
                    new UserRole
                    {
                        UserId = userId,
                        RoleId = role.Id
                    },
                    token);

                // JWT cũ không được tiếp tục sử dụng Role cũ.

                user.TokenVersion =
                    checked(user.TokenVersion + 1);

                await authRepo.SaveChangesAsync(token);

                return 200;
            },
            ct);

        if (result == 404)
        {
            return ApiResponse<AdminUserDto>.Fail(
                "Không tìm thấy User.", 404);
        }

        if (result == 403)
        {
            return ApiResponse<AdminUserDto>.Fail(
                "Không được thay đổi Role của tài khoản này.",
                403);
        }

        if (result == 400)
        {
            return ApiResponse<AdminUserDto>.Fail(
                "Role không hợp lệ.", 400);
        }

        var updated = await authRepo.GetByIdNoTrackingAsync(
            userId, ct);

        return ApiResponse<AdminUserDto>.Ok(
            Map(updated!),
            "Cập nhật Role thành công.");
    }

    // ==================== LOCK / UNLOCK USER ====================

    public async Task<ApiResponse<AdminUserDto>> ChangeStatusAsync(
        int actorId,
        int userId,
        ChangeUserStatusDto dto,
        CancellationToken ct = default)
    {
        if (actorId == userId && !dto.IsActive)
        {
            return ApiResponse<AdminUserDto>.Fail(
                "Không thể tự khóa tài khoản của mình.",
                409);
        }

        var result = await authRepo.InTransactionAsync(
            async token =>
            {
                var user = await authRepo.GetByIdAsync(
                    userId, token);

                if (user is null)
                    return 404;

                if (user.UserRoles.Any(ur =>
                    ur.Role.RoleName is "Admin" or "Patient"))
                {
                    return 403;
                }

                if (!dto.IsActive && user.Doctor is not null)
                {
                    var hasAppointments =
                        await authRepo.HasActiveAppointmentsAsync(
                            user.Doctor.Id, token);

                    if (hasAppointments)
                        return 409;
                }

                if (user.IsActive != dto.IsActive)
                {
                    user.IsActive = dto.IsActive;

                    // Không cho JWT cũ hoạt động trở lại
                    // khi tài khoản được mở khóa.

                    user.TokenVersion =
                        checked(user.TokenVersion + 1);

                    await authRepo.SaveChangesAsync(token);
                }

                return 200;
            },
            ct);

        if (result == 404)
        {
            return ApiResponse<AdminUserDto>.Fail(
                "Không tìm thấy User.", 404);
        }

        if (result == 403)
        {
            return ApiResponse<AdminUserDto>.Fail(
                "Không thay đổi trạng thái Admin hoặc Patient " +
                "tại màn hình này.",
                403);
        }

        if (result == 409)
        {
            return ApiResponse<AdminUserDto>.Fail(
                "Bác sĩ còn lịch hẹn chưa được xử lý.",
                409);
        }

        var updated = await authRepo.GetByIdNoTrackingAsync(
            userId, ct);

        return ApiResponse<AdminUserDto>.Ok(
            Map(updated!),
            "Cập nhật trạng thái tài khoản thành công.");
    }

    // ==================== PASSWORD HELPER ====================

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
}