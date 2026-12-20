using Hospital.Application.Common;

namespace Hospital.Application.ConsultationRooms;

public interface IConsultationRoomService
{
    Task<ApiResponse<List<ConsultationRoomDto>>>
        GetAllAsync();

    Task<ApiResponse<ConsultationRoomDto>>
        GetByIdAsync(int id);

    Task<ApiResponse<ConsultationRoomDto>>
        CreateAsync(CreateConsultationRoomDto dto);

    Task<ApiResponse<ConsultationRoomDto>>
        UpdateAsync(
            int id,
            UpdateConsultationRoomDto dto);

    Task<ApiResponse<ConsultationRoomDto>>
        ChangeStatusAsync(
            int id,
            bool isActive);

    Task<ApiResponse<List<RoomAvailabilityDto>>>
        GetAvailableRoomsAsync(
            DayOfWeek day,
            TimeOnly start,
            TimeOnly end,
            int? excludeScheduleId);
}