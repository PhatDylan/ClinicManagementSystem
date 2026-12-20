using System.Text.RegularExpressions;
using Hospital.Application.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;
using Hospital.Application.Interfaces;

namespace Hospital.Application.ConsultationRooms;

public sealed class ConsultationRoomService(IConsultationRoomRepository repo, ICacheService cache) : IConsultationRoomService
{
    private const string RoomsAllCacheKey = "catalog:consultation-rooms:all";
    // ==================== HELPERS ====================

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();

    public static string DisplayName(ConsultationRoom room)
    {
        return string.IsNullOrWhiteSpace(room.Location)
            ? $"{room.Code} - {room.Name}"
            : $"{room.Code} - {room.Name} - {room.Location}";
    }

    private static ConsultationRoomDto Map(
        ConsultationRoom room) => new()
    {
        Id = room.Id,
        Code = room.Code,
        Name = room.Name,
        Location = room.Location,
        DisplayName = DisplayName(room),
        IsActive = room.IsActive
    };

    private static string? Validate(
        string? name,
        string? location)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Tên phòng không được để trống.";

        if (name.Trim().Length > 100)
            return "Tên phòng tối đa 100 ký tự.";

        if (location?.Trim().Length > 100)
            return "Vị trí phòng tối đa 100 ký tự.";

        return null;
    }

    // ==================== GET ALL ====================

    public async Task<ApiResponse<List<ConsultationRoomDto>>> GetAllAsync()
    {
       
        var cached = await cache.GetAsync<List<ConsultationRoomDto>>(RoomsAllCacheKey);
        if (cached is not null)
        {
            return ApiResponse<List<ConsultationRoomDto>>.Ok(
                cached,
                "Lấy danh sách phòng khám thành công.");
        }

      
        var rooms = await repo.GetAllAsync();
        var result = rooms.Select(Map).ToList();

      
        await cache.SetAsync(RoomsAllCacheKey, result, TimeSpan.FromMinutes(10));

        return ApiResponse<List<ConsultationRoomDto>>.Ok(
            result,
            "Lấy danh sách phòng khám thành công.");
    }

    // ==================== GET BY ID ====================

    public async Task<ApiResponse<ConsultationRoomDto>>
        GetByIdAsync(int id)
    {
        var room = await repo.GetByIdAsync(id);

        if (room is null)
        {
            return ApiResponse<ConsultationRoomDto>.Fail(
                "Không tìm thấy phòng khám.", 404);
        }

        return ApiResponse<ConsultationRoomDto>.Ok(
            Map(room));
    }

    // ==================== CREATE ROOM ====================

    public async Task<ApiResponse<ConsultationRoomDto>>
        CreateAsync(CreateConsultationRoomDto dto)
    {
        var code = (dto.Code ?? "")
            .Trim()
            .ToUpperInvariant();

        if (!Regex.IsMatch(
            code,
            @"^[A-Z0-9][A-Z0-9_-]{0,29}$"))
        {
            return ApiResponse<ConsultationRoomDto>.Fail(
                "Mã phòng không hợp lệ.", 400);
        }

        var error = Validate(dto.Name, dto.Location);

        if (error is not null)
        {
            return ApiResponse<ConsultationRoomDto>.Fail(
                error, 400);
        }

        try
        {
            return await repo.InTransactionAsync(async () =>
            {
                if (await repo.CodeExistsAsync(code))
                {
                    return ApiResponse<ConsultationRoomDto>.Fail(
                        "Mã phòng khám đã tồn tại.", 409);
                }

                var room = new ConsultationRoom
                {
                    Code = code,
                    Name = dto.Name.Trim(),
                    Location = Clean(dto.Location),
                    IsActive = true
                };

                await repo.AddAsync(room);

                await repo.SaveChangesAsync();
                await cache.RemoveAsync(RoomsAllCacheKey);

                return ApiResponse<ConsultationRoomDto>.Ok(
                    Map(room),
                    "Thêm phòng khám thành công.");
            });
        }
        catch (AppointmentBookingConflictException)
        {
            return ApiResponse<ConsultationRoomDto>.Fail(
                "Mã phòng đã tồn tại hoặc dữ liệu đang được cập nhật.",
                409);
        }
    }

    // ==================== UPDATE ROOM ====================

    public async Task<ApiResponse<ConsultationRoomDto>>
        UpdateAsync(
            int id,
            UpdateConsultationRoomDto dto)
    {
        var error = Validate(dto.Name, dto.Location);

        if (error is not null)
        {
            return ApiResponse<ConsultationRoomDto>.Fail(
                error, 400);
        }

        try
        {
            return await repo.InTransactionAsync(async () =>
            {
                var room = await repo.GetByIdAsync(id);

                if (room is null)
                {
                    return ApiResponse<ConsultationRoomDto>.Fail(
                        "Không tìm thấy phòng khám.", 404);
                }

                var newName = dto.Name.Trim();
                var newLocation = Clean(dto.Location);

                var changed =
                    room.Name != newName ||
                    room.Location != newLocation;

                if (changed &&
                    await repo.HasActiveAppointmentsAsync(id))
                {
                    return ApiResponse<ConsultationRoomDto>.Fail(
                        "Phòng đang có lịch hẹn chưa kết thúc. " +
                        "Không thể đổi tên hoặc vị trí phòng.",
                        409);
                }

                room.Name = newName;
                room.Location = newLocation;

                await repo.SaveChangesAsync();
                await cache.RemoveAsync(RoomsAllCacheKey);

                return ApiResponse<ConsultationRoomDto>.Ok(
                    Map(room),
                    "Cập nhật phòng khám thành công.");
            });
        }
        catch (AppointmentBookingConflictException)
        {
            return ApiResponse<ConsultationRoomDto>.Fail(
                "Dữ liệu phòng khám đang thay đổi. Vui lòng thử lại.",
                409);
        }
    }

    // ==================== ACTIVATE / DEACTIVATE ====================

    public async Task<ApiResponse<ConsultationRoomDto>>
        ChangeStatusAsync(
            int id,
            bool isActive)
    {
        try
        {
            return await repo.InTransactionAsync(async () =>
            {
                var room = await repo.GetByIdAsync(id);

                if (room is null)
                {
                    return ApiResponse<ConsultationRoomDto>.Fail(
                        "Không tìm thấy phòng khám.", 404);
                }

                if (room.IsActive == isActive)
                {
                    return ApiResponse<ConsultationRoomDto>.Ok(
                        Map(room),
                        "Trạng thái phòng không thay đổi.");
                }

                if (!isActive)
                {
                    if (await repo.HasActiveSchedulesAsync(id))
                    {
                        return ApiResponse<ConsultationRoomDto>.Fail(
                            "Phòng còn ca làm việc đang hoạt động. " +
                            "Vui lòng điều phối các ca trước.",
                            409);
                    }

                    if (await repo.HasActiveAppointmentsAsync(id))
                    {
                        return ApiResponse<ConsultationRoomDto>.Fail(
                            "Phòng còn lịch hẹn chưa kết thúc.",
                            409);
                    }
                }

                room.IsActive = isActive;

                await repo.SaveChangesAsync();
                await cache.RemoveAsync(RoomsAllCacheKey);

                return ApiResponse<ConsultationRoomDto>.Ok(
                    Map(room),
                    isActive
                        ? "Đã mở lại phòng khám."
                        : "Đã ngừng sử dụng phòng khám.");
            });
        }
        catch (AppointmentBookingConflictException)
        {
            return ApiResponse<ConsultationRoomDto>.Fail(
                "Dữ liệu phòng đang thay đổi. Vui lòng thử lại.",
                409);
        }
    }

    // ==================== AVAILABLE ROOMS ====================

    public async Task<ApiResponse<List<RoomAvailabilityDto>>>
        GetAvailableRoomsAsync(
            DayOfWeek day,
            TimeOnly start,
            TimeOnly end,
            int? excludeScheduleId)
    {
        if (!Enum.IsDefined(day) || start >= end)
        {
            return ApiResponse<List<RoomAvailabilityDto>>.Fail(
                "Ngày hoặc khung giờ không hợp lệ.", 400);
        }

        var rooms = await repo.GetAllAsync();

        var conflicts = await repo.GetRoomSchedulesAsync(
            day,
            start,
            end,
            excludeScheduleId);

        var result = rooms
            .Where(r => r.IsActive)
            .Select(room =>
            {
                var conflict = conflicts.FirstOrDefault(
                    s => s.ConsultationRoomId == room.Id);

                return new RoomAvailabilityDto
                {
                    Id = room.Id,
                    Code = room.Code,
                    Name = room.Name,
                    Location = room.Location,
                    DisplayName = DisplayName(room),

                    IsAvailable = conflict is null,

                    ConflictScheduleId = conflict?.Id,

                    ConflictDoctorName =
                        conflict?.Doctor?.FullName,

                    ConflictStartTime =
                        conflict?.StartTime,

                    ConflictEndTime =
                        conflict?.EndTime
                };
            })
            .OrderByDescending(r => r.IsAvailable)
            .ThenBy(r => r.Code)
            .ToList();

        return ApiResponse<List<RoomAvailabilityDto>>.Ok(
            result,
            "Kiểm tra phòng khám khả dụng thành công.");
    }
}