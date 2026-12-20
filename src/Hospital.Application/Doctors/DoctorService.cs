using Hospital.Application.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;
using Hospital.Application.Interfaces;

namespace Hospital.Application.Doctors;

public sealed class DoctorService(IDoctorRepository repo, ICacheService cache) : IDoctorService
{

    private const string DoctorsAllCacheKey = "doctors:all";
    // ==================== MAP ====================

    private static DoctorDto Map(Doctor doctor) => new()
    {
        Id = doctor.Id,

        UserId = doctor.UserId,

        FullName = doctor.FullName,

        Specialty = doctor.Specialty,

        Phone = doctor.Phone,

        Email = doctor.Email,

        ClinicRoom = doctor.ClinicRoom,

        IsActive = doctor.IsActive
    };

    // ==================== GET ALL ====================

    public async Task<ApiResponse<List<DoctorDto>>> GetAllAsync(CancellationToken ct = default)
    {

        var cached = await cache.GetAsync<List<DoctorDto>>(DoctorsAllCacheKey);
        if (cached is not null)
        {
            return ApiResponse<List<DoctorDto>>.Ok(
                cached,
                "Lấy danh sách bác sĩ thành công.");
        }


        var doctors = await repo.GetAllAsync(ct);
        var result = doctors.Select(Map).ToList();

        await cache.SetAsync(DoctorsAllCacheKey, result, TimeSpan.FromMinutes(10));

        return ApiResponse<List<DoctorDto>>.Ok(
            result,
            "Lấy danh sách bác sĩ thành công.");
    }

    // ==================== GET BY ID ====================

    public async Task<ApiResponse<DoctorDto>> GetByIdAsync(
        int id,
        CancellationToken ct = default)
    {
        if (id <= 0)
        {
            return ApiResponse<DoctorDto>.Fail(
                "DoctorId không hợp lệ.",
                400);
        }

        var doctor = await repo.GetByIdAsync(
            id,
            ct);

        if (doctor is null)
        {
            return ApiResponse<DoctorDto>.Fail(
                "Không tìm thấy bác sĩ.",
                404);
        }

        return ApiResponse<DoctorDto>.Ok(
            Map(doctor),
            "Lấy thông tin bác sĩ thành công.");
    }

    // ==================== CREATE ====================

    public async Task<ApiResponse<DoctorDto>> CreateAsync(
        CreateDoctorDto dto,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName) ||
            string.IsNullOrWhiteSpace(dto.Specialty))
        {
            return ApiResponse<DoctorDto>.Fail(
                "Họ tên và chuyên khoa không được để trống.",
                400);
        }

        if (dto.ClinicRoom?.Trim().Length > 100)
        {
            return ApiResponse<DoctorDto>.Fail(
                "Phòng khám tối đa 100 ký tự.",
                400);
        }

        var doctor = new Doctor
        {
            FullName = dto.FullName.Trim(),

            Specialty = dto.Specialty.Trim(),

            Phone = NullIfEmpty(dto.Phone),

            Email = NullIfEmpty(dto.Email),

            ClinicRoom = NullIfEmpty(dto.ClinicRoom),

            IsActive = true,

            UserId = null
        };

        await repo.AddAsync(
            doctor,
            ct);

        await repo.SaveChangesAsync(ct);

        await cache.RemoveAsync(DoctorsAllCacheKey);

        return ApiResponse<DoctorDto>.Ok(
            Map(doctor),
            "Thêm bác sĩ thành công.");
    }

    // ==================== UPDATE ====================

    public async Task<ApiResponse<DoctorDto>> UpdateAsync(
        int id,
        UpdateDoctorDto dto,
        CancellationToken ct = default)
    {
        if (id <= 0)
        {
            return ApiResponse<DoctorDto>.Fail(
                "DoctorId không hợp lệ.",
                400);
        }

        if (string.IsNullOrWhiteSpace(dto.FullName) ||
            string.IsNullOrWhiteSpace(dto.Specialty))
        {
            return ApiResponse<DoctorDto>.Fail(
                "Họ tên và chuyên khoa không được để trống.",
                400);
        }

        if (dto.ClinicRoom?.Trim().Length > 100)
        {
            return ApiResponse<DoctorDto>.Fail(
                "Phòng khám tối đa 100 ký tự.",
                400);
        }

        var doctor = await repo.GetByIdAsync(
            id,
            ct);

        if (doctor is null)
        {
            return ApiResponse<DoctorDto>.Fail(
                "Không tìm thấy bác sĩ.",
                404);
        }

        if (!doctor.IsActive)
        {
            return ApiResponse<DoctorDto>.Fail(
                "Không thể sửa bác sĩ đã ngừng hoạt động.",
                409);
        }

        doctor.FullName = dto.FullName.Trim();

        doctor.Specialty = dto.Specialty.Trim();

        doctor.Phone = NullIfEmpty(dto.Phone);

        doctor.Email = NullIfEmpty(dto.Email);

        // Admin được quyền thay đổi hoặc bỏ phân phòng.

        doctor.ClinicRoom = NullIfEmpty(dto.ClinicRoom);

        // Không thay đổi UserId, Email khôi phục,
        // mật khẩu hoặc thông tin chuyên môn khác.

        await repo.SaveChangesAsync(ct);
        await cache.RemoveAsync(DoctorsAllCacheKey);

        return ApiResponse<DoctorDto>.Ok(
            Map(doctor),
            "Cập nhật bác sĩ thành công.");
    }

    // ==================== DEACTIVATE ====================

    public async Task<ApiResponse<DoctorDto>> DeactivateAsync(
        int id,
        CancellationToken ct = default)
    {
        var doctor = await repo.GetByIdAsync(
            id,
            ct);

        if (doctor is null)
        {
            return ApiResponse<DoctorDto>.Fail(
                "Không tìm thấy bác sĩ.",
                404);
        }

        if (!doctor.IsActive)
        {
            return ApiResponse<DoctorDto>.Fail(
                "Bác sĩ đã ngừng hoạt động.",
                409);
        }

        if (await repo.HasActiveAppointmentsAsync(id, ct))
        {
            return ApiResponse<DoctorDto>.Fail(
                "Bác sĩ đang có lịch hẹn chưa kết thúc. " +
                "Vui lòng xử lý các lịch hẹn trước.",
                409);
        }

        doctor.IsActive = false;

        await repo.SaveChangesAsync(ct);
        await cache.RemoveAsync(DoctorsAllCacheKey);

        return ApiResponse<DoctorDto>.Ok(
            Map(doctor),
            "Đã ngừng hoạt động bác sĩ.");
    }

    // =====================================================
    // GET MY CLINIC ROOM - NEW
    // =====================================================

    public async Task<ApiResponse<DoctorClinicRoomDto>>
        GetMyClinicRoomAsync(
            int userId,
            CancellationToken ct = default)
    {
        if (userId <= 0)
        {
            return ApiResponse<DoctorClinicRoomDto>.Fail(
                "Tài khoản không hợp lệ.",
                401);
        }

        var doctor = await repo.GetByUserIdAsync(
            userId,
            ct);

        if (doctor is null)
        {
            return ApiResponse<DoctorClinicRoomDto>.Fail(
                "Không tìm thấy hồ sơ bác sĩ liên kết.",
                404);
        }

        var result = new DoctorClinicRoomDto
        {
            DoctorId = doctor.Id,

            ClinicRoom = doctor.ClinicRoom
        };

        return ApiResponse<DoctorClinicRoomDto>.Ok(
            result,
            "Lấy thông tin phòng khám thành công.");
    }

    // ==================== HELPERS ====================

    private static string? NullIfEmpty(string? value)
    {
        return string.IsNullOrWhiteSpace(value)

            ? null

            : value.Trim();
    }
}