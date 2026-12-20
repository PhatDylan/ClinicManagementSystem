using Hospital.Application.Common;

namespace Hospital.Application.Appointments;

public interface IAppointmentService
{
    // ==================== SCHEDULES ====================

    Task<ApiResponse<List<DoctorScheduleDto>>>
        GetAllSchedulesAsync();

    Task<ApiResponse<List<DoctorScheduleDto>>>
        GetSchedulesAsync(int doctorId);

    Task<ApiResponse<DoctorScheduleDto>>
        CreateScheduleAsync(SaveDoctorScheduleDto dto);

    Task<ApiResponse<DoctorScheduleDto>>
        UpdateScheduleAsync(int id, SaveDoctorScheduleDto dto);

    Task<ApiResponse<bool>>
        DeactivateScheduleAsync(int id);

    Task<ApiResponse<DoctorScheduleDispatchContextDto>>
        GetDispatchContextAsync(int scheduleId, DateOnly date);

    Task<ApiResponse<DoctorScheduleDispatchResultDto>>
        DispatchScheduleAsync(
            int scheduleId,
            int actorUserId,
            DispatchDoctorScheduleRequest request);

    // ==================== APPOINTMENTS ====================

    Task<ApiResponse<List<AppointmentDto>>>
        GetAllAsync(DateTime? from, DateTime? to);

    Task<ApiResponse<List<AppointmentDto>>>
        GetMyAppointmentsAsync(int userId);

    Task<ApiResponse<List<AppointmentDto>>>
        GetDoctorAppointmentsAsync(int userId);

    Task<ApiResponse<AppointmentAvailabilityDto>>
        GetAvailableSlotsAsync(
            int doctorId,
            int actorUserId,
            bool isReceptionist,
            int? patientId,
            DateOnly? date,
            int? excludeAppointmentId = null);

    Task<ApiResponse<AppointmentDto>>
        RescheduleBookedAppointmentAsync(
            int id,
            int actorUserId,
            bool isReceptionist,
            RescheduleBookedAppointmentDto request);

    Task<ApiResponse<int>> CloseMissedAppointmentsAsync(
        int actorUserId,
        DateOnly? date);

    Task<ApiResponse<AppointmentDto>>
        CreateAsync(
            CreateAppointmentDto dto,
            int actorUserId);

    Task<ApiResponse<AppointmentDto>>
        BookForPatientAsync(
            int userId,
            PatientBookAppointmentDto dto);

    Task<ApiResponse<AppointmentDto>>
        ChangeStatusAsync(
            int id,
            int actorUserId,
            string operation,
            bool isStaff);

    // ==================== ROOM HISTORY ====================

    Task<ApiResponse<List<AppointmentRoomHistoryDto>>>
        GetRoomHistoryAsync(
            int id,
            int actorUserId,
            string role);

    // ==================== FOLLOW-UP ====================

    Task<ApiResponse<List<AppointmentDto>>>
        GetPendingFollowUpsAsync(int receptionistUserId);

    Task<ApiResponse<List<AppointmentDto>>>
        GetMyFollowUpsAsync(int patientUserId);

    Task<ApiResponse<List<FollowUpSlotDto>>>
        GetFollowUpSlotsAsync(
            int id,
            int actorUserId,
            bool isReceptionist,
            DateOnly? date);

    Task<ApiResponse<AppointmentDto>>
        ConfirmFollowUpAsync(
            int id,
            int actorUserId,
            bool isReceptionist,
            ConfirmFollowUpDto dto);

    Task<ApiResponse<AppointmentDto>>
        RescheduleFollowUpAsync(
            int id,
            int actorUserId,
            bool isReceptionist,
            ConfirmFollowUpDto dto);

    Task<ApiResponse<AppointmentDto>>
        CancelFollowUpAsync(
            int id,
            int actorUserId,
            bool isReceptionist);

    // ==================== SERVICES ====================

    Task<ApiResponse<List<BookableServiceDto>>>
        GetBookableServicesAsync();
}