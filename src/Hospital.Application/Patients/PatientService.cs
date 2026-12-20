using System.ComponentModel.DataAnnotations;
using AutoMapper;
using Hospital.Application.Common;
using Hospital.Application.Interfaces;
using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;

namespace Hospital.Application.Patients;

public sealed class PatientService(
    IPatientRepository repo,
    IPasswordHasher passwordHasher,
    IMapper mapper) : IPatientService
{
    // ==================== VALIDATION ====================

    private static string? ValidatePatient(CreatePatientDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName))
            return "Họ tên không được để trống.";

        if (!dto.DateOfBirth.HasValue ||
            dto.DateOfBirth.Value.Date > DateTime.Today ||
            dto.DateOfBirth.Value.Date < DateTime.Today.AddYears(-150))
        {
            return "Ngày sinh không hợp lệ.";
        }

        if (!new[] { "Male", "Female", "Other" }
            .Contains(
                dto.Gender?.Trim(),
                StringComparer.OrdinalIgnoreCase))
        {
            return "Giới tính phải là Male, Female hoặc Other.";
        }

        var email = NormalizeEmail(dto.Email);

        if (email is not null &&
            (email.Length > 100 ||
             !new EmailAddressAttribute().IsValid(email)))
        {
            return "Email không hợp lệ.";
        }

        return null;
    }

    private static string NormalizeGender(string gender)
    {
        return gender.Trim().ToLowerInvariant() switch
        {
            "male" => "Male",

            "female" => "Female",

            _ => "Other"
        };
    }

    private static string? NormalizeEmail(string? email)
    {
        return string.IsNullOrWhiteSpace(email)
            ? null
            : email.Trim();
    }

    // ==================== MAP DTO ====================

    private PatientDto MapPatient(Patient patient)
    {
        var result = mapper.Map<PatientDto>(patient);

        result.Email = patient.Email;

        return result;
    }

    // ==================== GET PAGED ====================

    public async Task<ApiResponse<PagedResult<PatientDto>>> GetPagedAsync(
        string? keyword,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            return ApiResponse<PagedResult<PatientDto>>.Fail(
                "Page phải >= 1 và PageSize từ 1 đến 100.",
                400);
        }

        var (patients, total) = await repo.GetPagedAsync(
            keyword?.Trim(),
            page,
            pageSize,
            ct);

        var result = new PagedResult<PatientDto>
        {
            Items = patients.Select(MapPatient).ToList(),

            TotalItems = total,

            Page = page,

            PageSize = pageSize
        };

        return ApiResponse<PagedResult<PatientDto>>.Ok(
            result,
            "Lấy danh sách bệnh nhân thành công.");
    }

    // ==================== GET BY ID ====================

    public async Task<ApiResponse<PatientDto>> GetByIdAsync(
        int id,
        CancellationToken ct = default)
    {
        var patient = await repo.GetByIdAsync(id, ct);

        if (patient is null)
        {
            return ApiResponse<PatientDto>.Fail(
                "Không tìm thấy bệnh nhân.",
                404);
        }

        return ApiResponse<PatientDto>.Ok(
            MapPatient(patient));
    }

    // ==================== CREATE PATIENT ====================

    public async Task<ApiResponse<PatientDto>> CreateAsync(
        CreatePatientDto dto,
        CancellationToken ct = default)
    {
        var error = ValidatePatient(dto);

        if (error is not null)
        {
            return ApiResponse<PatientDto>.Fail(
                error,
                400);
        }

        if (!string.IsNullOrWhiteSpace(dto.Phone) &&
            await repo.PatientExistsAsync(
                dto.FullName.Trim(),
                dto.DateOfBirth!.Value.Date,
                dto.Phone.Trim(),
                ct))
        {
            return ApiResponse<PatientDto>.Fail(
                "Có hồ sơ bệnh nhân tương tự. " +
                "Vui lòng kiểm tra trước khi tạo.",
                409);
        }

        var patient = mapper.Map<Patient>(dto);

        patient.FullName = dto.FullName.Trim();

        patient.Gender = NormalizeGender(dto.Gender);

        patient.DateOfBirth = dto.DateOfBirth!.Value.Date;

        patient.Phone = dto.Phone?.Trim();

        patient.Email = NormalizeEmail(dto.Email);

        patient.Address = dto.Address?.Trim();

        await repo.AddAsync(patient, ct);

        await repo.SaveChangesAsync(ct);

        return ApiResponse<PatientDto>.Ok(
            MapPatient(patient),
            "Tạo hồ sơ bệnh nhân thành công.");
    }

    // ==================== UPDATE PATIENT ====================

    public async Task<ApiResponse<PatientDto>> UpdateAsync(
        int id,
        UpdatePatientDto dto,
        CancellationToken ct = default)
    {
        var patient = await repo.GetByIdAsync(id, ct);

        if (patient is null)
        {
            return ApiResponse<PatientDto>.Fail(
                "Không tìm thấy bệnh nhân.",
                404);
        }

        var error = ValidatePatient(dto);

        if (error is not null)
        {
            return ApiResponse<PatientDto>.Fail(
                error,
                400);
        }

        patient.FullName = dto.FullName.Trim();

        patient.DateOfBirth = dto.DateOfBirth!.Value.Date;

        patient.Gender = NormalizeGender(dto.Gender);

        patient.Phone = dto.Phone?.Trim();

        patient.Address = dto.Address?.Trim();

        // Các form cũ chưa gửi Email.
        // Không tự động xóa Email đã có.

        if (!string.IsNullOrWhiteSpace(dto.Email))
        {
            patient.Email = NormalizeEmail(dto.Email);
        }

        await repo.SaveChangesAsync(ct);

        return ApiResponse<PatientDto>.Ok(
            MapPatient(patient),
            "Cập nhật bệnh nhân thành công.");
    }

    // ==================== PATIENT REGISTER ====================

    public async Task<ApiResponse<PatientDto>> RegisterAsync(
        PatientSignUpDto dto,
        CancellationToken ct = default)
    {
        var error = ValidatePatient(dto);

        if (error is not null)
        {
            return ApiResponse<PatientDto>.Fail(
                error,
                400);
        }

        var username = dto.Username?.Trim() ?? "";

        if (username.Length < 3 ||
            username.Length > 100 ||
            string.IsNullOrWhiteSpace(dto.Password) ||
            dto.Password.Length < 12)
        {
            return ApiResponse<PatientDto>.Fail(
                "Thông tin đăng ký không hợp lệ.",
                400);
        }

        if (await repo.UsernameExistsAsync(username, ct))
        {
            return ApiResponse<PatientDto>.Fail(
                "Username đã được sử dụng.",
                409);
        }

        // Không tự động chiếm quyền sở hữu hồ sơ có sẵn.

        if (!string.IsNullOrWhiteSpace(dto.Phone) &&
            await repo.PatientExistsAsync(
                dto.FullName.Trim(),
                dto.DateOfBirth!.Value.Date,
                dto.Phone.Trim(),
                ct))
        {
            return ApiResponse<PatientDto>.Fail(
                "Có hồ sơ tương tự trong hệ thống. " +
                "Vui lòng liên hệ lễ tân để xác minh " +
                "và liên kết tài khoản.",
                409);
        }

        var role = await repo.GetPatientRoleAsync(ct);

        if (role is null)
        {
            return ApiResponse<PatientDto>.Fail(
                "Chưa cấu hình Role Patient.",
                500);
        }

        var patient = mapper.Map<Patient>(dto);

        patient.FullName = dto.FullName.Trim();

        patient.Gender = NormalizeGender(dto.Gender);

        patient.DateOfBirth = dto.DateOfBirth!.Value.Date;

        patient.Phone = dto.Phone?.Trim();

        patient.Email = NormalizeEmail(dto.Email);

        patient.Address = dto.Address?.Trim();

        var user = new User
        {
            Username = username,

            PasswordHash = passwordHasher.Hash(dto.Password),

            IsActive = true,

            CreatedAt = DateTime.UtcNow,

            Patient = patient
        };

        user.UserRoles.Add(new UserRole
        {
            User = user,

            RoleId = role.Id
        });

        await repo.AddUserAsync(user, ct);

        await repo.SaveChangesAsync(ct);

        return ApiResponse<PatientDto>.Ok(
            MapPatient(patient),
            "Đăng ký thành công. Bạn có thể đăng nhập.");
    }

    // ==================== GET MY PROFILE ====================

    public async Task<ApiResponse<PatientDto>> GetMyProfileAsync(
        int userId,
        CancellationToken ct = default)
    {
        var patient = await repo.GetByUserIdAsync(
            userId,
            ct);

        if (patient is null)
        {
            return ApiResponse<PatientDto>.Fail(
                "Không tìm thấy hồ sơ bệnh nhân.",
                404);
        }

        return ApiResponse<PatientDto>.Ok(
            MapPatient(patient));
    }

    // ==================== UPDATE MY PROFILE ====================

    public async Task<ApiResponse<PatientDto>> UpdateMyProfileAsync(
        int userId,
        UpdateMyPatientDto dto,
        CancellationToken ct = default)
    {
        var patient = await repo.GetByUserIdAsync(
            userId,
            ct);

        if (patient is null)
        {
            return ApiResponse<PatientDto>.Fail(
                "Không tìm thấy hồ sơ bệnh nhân.",
                404);
        }

        // Patient chỉ được cập nhật thông tin liên hệ.
        // Không được tự sửa Email hoặc thông tin định danh.

        patient.Phone = dto.Phone?.Trim();

        patient.Address = dto.Address?.Trim();

        await repo.SaveChangesAsync(ct);

        return ApiResponse<PatientDto>.Ok(
            MapPatient(patient),
            "Cập nhật hồ sơ cá nhân thành công.");
    }

    // ==================== LINK PATIENT ACCOUNT ====================

    public async Task<ApiResponse<LinkedPatientAccountDto>>
        LinkPatientAccountAsync(
            int patientId,
            int actorUserId,
            LinkPatientAccountDto dto,
            CancellationToken ct = default)
    {
        if (patientId <= 0)
        {
            return ApiResponse<LinkedPatientAccountDto>.Fail(
                "PatientId không hợp lệ.",
                400);
        }

        var username = dto.Username?.Trim() ?? "";

        if (username.Length < 3 ||
            username.Length > 100 ||
            string.IsNullOrWhiteSpace(dto.Password) ||
            dto.Password.Length < 12)
        {
            return ApiResponse<LinkedPatientAccountDto>.Fail(
                "Username hoặc Password không hợp lệ.",
                400);
        }

        return await repo.InTransactionAsync(
            async token =>
            {
                var canLink =
                    await repo.CanLinkPatientAccountAsync(
                        actorUserId,
                        token);

                if (!canLink)
                {
                    return ApiResponse<LinkedPatientAccountDto>.Fail(
                        "Bạn không được phép liên kết tài khoản bệnh nhân.",
                        403);
                }

                var patient = await repo.GetPatientForLinkAsync(
                    patientId,
                    token);

                if (patient is null)
                {
                    return ApiResponse<LinkedPatientAccountDto>.Fail(
                        "Không tìm thấy bệnh nhân.",
                        404);
                }

                if (patient.UserId.HasValue)
                {
                    return ApiResponse<LinkedPatientAccountDto>.Fail(
                        "Bệnh nhân đã có tài khoản đăng nhập.",
                        409);
                }

                if (await repo.UsernameExistsAsync(
                        username,
                        token))
                {
                    return ApiResponse<LinkedPatientAccountDto>.Fail(
                        "Username đã tồn tại.",
                        409);
                }

                var role = await repo.GetPatientRoleAsync(token);

                if (role is null)
                {
                    return ApiResponse<LinkedPatientAccountDto>.Fail(
                        "Chưa cấu hình Role Patient.",
                        500);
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

                    RoleId = role.Id
                });

                patient.User = user;

                await repo.AddUserAsync(user, token);

                await repo.SaveChangesAsync(token);

                var result = new LinkedPatientAccountDto
                {
                    PatientId = patient.Id,

                    UserId = user.Id,

                    Username = user.Username,

                    FullName = patient.FullName,

                    RoleName = "Patient"
                };

                return ApiResponse<LinkedPatientAccountDto>.Ok(
                    result,
                    "Liên kết tài khoản bệnh nhân thành công.");
            },
            ct);
    }
}