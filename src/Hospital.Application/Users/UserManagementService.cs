using System.Text;
using AutoMapper;
using Hospital.Application.Common;
using Hospital.Application.Interfaces;
using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Application.Users;

public sealed class UserManagementService(
    IUserManagementRepository repo,
    IPasswordHasher passwordHasher,
    IMapper mapper,
    ICacheService cache) : IUserManagementService

{
    private static readonly string[] StaffRoles =
    [
        "Doctor",
        "Receptionist",
        "Technician",
        "Pharmacist"
    ];

    // ==================== MAPPING ====================

    private UserDto MapUser(User user)
    {
        var result = mapper.Map<UserDto>(user);

        // Lấy họ tên từ đúng hồ sơ được liên kết.

        if (user.Patient is not null)
        {
            result.FullName = user.Patient.FullName;
            result.Phone = user.Patient.Phone;
        }
        else if (user.Doctor is not null)
        {
            result.FullName = user.Doctor.FullName;
            result.Phone = user.Doctor.Phone;
            result.Email = user.Doctor.Email;
            result.Specialty = user.Doctor.Specialty;
            result.DoctorId = user.Doctor.Id;
        }
        else if (user.StaffProfile is not null)
        {
            result.FullName = user.StaffProfile.FullName;
            result.Phone = user.StaffProfile.Phone;
            result.Email = user.StaffProfile.Email;
        }

        result.Roles = user.UserRoles
            .Select(ur => ur.Role.RoleName)
            .Distinct()
            .ToList();

        return result;
    }

    // ==================== GET ALL ====================

    public async Task<ApiResponse<List<UserDto>>> GetAllAsync(
        CancellationToken ct = default)
    {
        var users = await repo.GetAllAsync(ct);

        var result = users
            .Select(MapUser)
            .ToList();

        return ApiResponse<List<UserDto>>.Ok(
            result,
            "Lấy danh sách tài khoản thành công.");
    }

    // ==================== GET BY ID ====================

    public async Task<ApiResponse<UserDto>> GetByIdAsync(
        int id,
        CancellationToken ct = default)
    {
        var user = await repo.GetByIdAsync(id, ct);

        if (user is null)
        {
            return ApiResponse<UserDto>.Fail(
                "Không tìm thấy tài khoản.",
                404);
        }

        return ApiResponse<UserDto>.Ok(MapUser(user));
    }

    // ==================== CREATE ====================

    public async Task<ApiResponse<UserDto>> CreateAsync(
        CreateUserDto dto,
        CancellationToken ct = default)
    {
        if (dto is null)
        {
            return ApiResponse<UserDto>.Fail(
                "Dữ liệu tài khoản không hợp lệ.",
                400);
        }

        var username = dto.Username?.Trim() ?? "";
        var fullName = dto.FullName?.Trim() ?? "";
        var roleName = dto.RoleName?.Trim() ?? "";

        if (username.Length < 3 ||
            username.Length > 100 ||
            string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(dto.Password) ||
            dto.Password.Length < 12 ||
            Encoding.UTF8.GetByteCount(dto.Password) > 72)
        {
            return ApiResponse<UserDto>.Fail(
                "Thông tin tài khoản không hợp lệ.",
                400);
        }

        if (!StaffRoles.Contains(
            roleName,
            StringComparer.Ordinal))
        {
            return ApiResponse<UserDto>.Fail(
                "Chỉ được tạo tài khoản nhân viên.",
                400);
        }

        if (roleName == "Doctor")
        {
            if (!dto.DoctorId.HasValue ||
                dto.DoctorId.Value <= 0)
            {
                return ApiResponse<UserDto>.Fail(
                    "Vui lòng chọn bác sĩ cần liên kết.",
                    400);
            }
        }
        else if (dto.DoctorId.HasValue)
        {
            return ApiResponse<UserDto>.Fail(
                "Chỉ tài khoản Doctor mới được liên kết DoctorId.",
                400);
        }

        try
        {
            return await repo.InTransactionAsync(
                async token =>
                {
                    // Kiểm tra Username.

                    if (await repo.UsernameExistsAsync(
                        username, token))
                    {
                        return ApiResponse<UserDto>.Fail(
                            "Username đã tồn tại.",
                            409);
                    }

                    // Kiểm tra Role.

                    var role = await repo.GetRoleByNameAsync(
                        roleName,
                        token);

                    if (role is null)
                    {
                        return ApiResponse<UserDto>.Fail(
                            "Không tìm thấy Role.",
                            404);
                    }

                    // Kiểm tra hồ sơ bác sĩ hiện có.

                    if (roleName == "Doctor")
                    {
                        var doctor =
                            await repo.GetDoctorForLinkAsync(
                                dto.DoctorId!.Value,
                                token);

                        if (doctor is null)
                        {
                            return ApiResponse<UserDto>.Fail(
                                "Không tìm thấy hồ sơ bác sĩ.",
                                404);
                        }

                        if (!doctor.IsActive)
                        {
                            return ApiResponse<UserDto>.Fail(
                                "Bác sĩ đã ngừng hoạt động.",
                                409);
                        }

                        if (doctor.UserId.HasValue)
                        {
                            return ApiResponse<UserDto>.Fail(
                                "Bác sĩ đã liên kết tài khoản.",
                                409);
                        }

                        if (string.IsNullOrWhiteSpace(
                            doctor.Specialty))
                        {
                            return ApiResponse<UserDto>.Fail(
                                "Hồ sơ bác sĩ chưa có chuyên khoa.",
                                400);
                        }
                    }

                    var user = new User
                    {
                        Username = username,
                        PasswordHash =
                            passwordHasher.Hash(dto.Password),
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };

                    user.UserRoles.Add(new UserRole
                    {
                        User = user,
                        RoleId = role.Id,
                        Role = role
                    });

                    // Nhân viên thông thường có StaffProfile.
                    // Doctor sử dụng hồ sơ Doctor đã tồn tại.

                    if (roleName != "Doctor")
                    {
                        user.StaffProfile = new StaffProfile
                        {
                            User = user,
                            FullName = fullName,
                            Phone = dto.Phone?.Trim(),
                            Email = dto.Email?.Trim(),
                            IsActive = true
                        };
                    }

                    await repo.AddAsync(user, token);

                    await repo.SaveChangesAsync(token);

                    // Liên kết bác sĩ có điều kiện để tránh
                    // hai tài khoản cùng liên kết một Doctor.

                    if (roleName == "Doctor")
                    {
                        var linked = await repo.TryLinkDoctorAsync(
                            dto.DoctorId!.Value,
                            user.Id,
                            token);

                        if (!linked)
                        {
                            throw new DoctorLinkConflictException();
                        }
                    }

                    var savedUser = await repo.GetByIdAsync(
                        user.Id,
                        token);

                    if (savedUser is null)
                    {
                        throw new InvalidOperationException(
                            "Không tải lại được tài khoản vừa tạo.");
                    }

                    var result = MapUser(savedUser);

                    if (roleName == "Doctor")
                    {
                        result.DoctorId = dto.DoctorId;
                    }

                    return ApiResponse<UserDto>.Ok(
                        result,
                        roleName == "Doctor"
                            ? "Tạo tài khoản và liên kết bác sĩ thành công."
                            : "Tạo tài khoản nhân viên thành công.");

                }, ct);

            if (roleName == "Doctor")
            {
                await cache.RemoveAsync("doctors:all");
            }



        }
        catch (DoctorLinkConflictException)
        {
            return ApiResponse<UserDto>.Fail(
                "Bác sĩ đã được liên kết bởi một yêu cầu khác. " +
                "Vui lòng tải lại danh sách.",
                409);
        }
        catch (DbUpdateException ex)
            when (IsUniqueConstraintError(ex))
        {
            return ApiResponse<UserDto>.Fail(
                "Username hoặc liên kết tài khoản đã tồn tại. " +
                "Vui lòng tải lại dữ liệu.",
                409);
        }
        catch (SqlException ex)
            when (ex.Number is 2601 or 2627)
        {
            return ApiResponse<UserDto>.Fail(
                "Dữ liệu tài khoản hoặc liên kết đã tồn tại.",
                409);
        }
        catch (SqlException ex)
            when (ex.Number == 1205)
        {
            return ApiResponse<UserDto>.Fail(
                "Có giao dịch khác đang cập nhật dữ liệu. " +
                "Vui lòng thử lại.",
                409);
        }
    }

    private static bool IsUniqueConstraintError(
        DbUpdateException exception)
    {
        return exception.InnerException is SqlException sql &&
            sql.Number is 2601 or 2627;
    }

    // ==================== UPDATE ====================

    public async Task<ApiResponse<UserDto>> UpdateAsync(
        int id,
        UpdateUserDto dto,
        CancellationToken ct = default)
    {
        var user = await repo.GetByIdAsync(id, ct);

        if (user is null)
        {
            return ApiResponse<UserDto>.Fail(
                "Không tìm thấy tài khoản.",
                404);
        }

        if (string.IsNullOrWhiteSpace(dto.FullName))
        {
            return ApiResponse<UserDto>.Fail(
                "Họ tên không được để trống.",
                400);
        }

        if (user.Doctor is not null)
        {
            if (string.IsNullOrWhiteSpace(dto.Specialty))
            {
                return ApiResponse<UserDto>.Fail(
                    "Bác sĩ phải có chuyên khoa.",
                    400);
            }

            user.Doctor.FullName = dto.FullName.Trim();
            user.Doctor.Phone = dto.Phone?.Trim();
            user.Doctor.Email = dto.Email?.Trim();
            user.Doctor.Specialty = dto.Specialty.Trim();
        }
        else if (user.StaffProfile is not null)
        {
            user.StaffProfile.FullName = dto.FullName.Trim();
            user.StaffProfile.Phone = dto.Phone?.Trim();
            user.StaffProfile.Email = dto.Email?.Trim();
        }
        else
        {
            return ApiResponse<UserDto>.Fail(
                "Tài khoản không có hồ sơ nhân viên.",
                400);
        }

        await repo.SaveChangesAsync(ct);

        if (user.Doctor is not null)
        {
            await cache.RemoveAsync("doctors:all");
        }

        return ApiResponse<UserDto>.Ok(
            MapUser(user),
            "Cập nhật nhân viên thành công.");
    }

    // ==================== UPDATE STATUS ====================

    public async Task<ApiResponse<UserDto>> UpdateStatusAsync(
        int id,
        int actorUserId,
        UpdateUserStatusDto dto,
        CancellationToken ct = default)
    {
        var user = await repo.GetByIdAsync(id, ct);

        if (user is null)
        {
            return ApiResponse<UserDto>.Fail(
                "Không tìm thấy tài khoản.",
                404);
        }

        if (id == actorUserId && !dto.IsActive)
        {
            return ApiResponse<UserDto>.Fail(
                "Không thể tự khóa tài khoản.",
                409);
        }

        // Đồng bộ với giới hạn thao tác trên giao diện Admin.

        if (user.UserRoles.Any(ur =>
            ur.Role.RoleName is "Admin" or "Patient"))
        {
            return ApiResponse<UserDto>.Fail(
                "Không thay đổi trạng thái Admin hoặc Patient " +
                "bằng chức năng này.",
                403);
        }

        user.IsActive = dto.IsActive;

        if (user.Doctor is not null)
        {
            user.Doctor.IsActive = dto.IsActive;
        }

        if (user.StaffProfile is not null)
        {
            user.StaffProfile.IsActive = dto.IsActive;
        }

        await repo.SaveChangesAsync(ct);

        if (user.Doctor is not null)
        {
            await cache.RemoveAsync("doctors:all");
        }

        return ApiResponse<UserDto>.Ok(
            MapUser(user),
            dto.IsActive
                ? "Mở khóa tài khoản thành công."
                : "Khóa tài khoản thành công.");
    }

    private sealed class DoctorLinkConflictException : Exception
    {
        public DoctorLinkConflictException()
            : base("Doctor đã được liên kết đồng thời.")
        {
        }
    }
}