using Hospital.Application.Common;

namespace Hospital.Application.Notifications;

public interface INotificationService
{
    Task<ApiResponse<NotificationInboxDto>> GetMineAsync(int userId, IReadOnlyCollection<string> tokenRoles, CancellationToken ct = default);

    Task<ApiResponse<bool>> SubmitDoctorScheduleAbsenceAsync(
        int doctorUserId,
        int scheduleId,
        DateOnly requestedDate,
        string reason,
        CancellationToken ct = default);

    Task<ApiResponse<bool>> MarkDoctorScheduleReadAsync(
        int userId,
        int notificationId,
        CancellationToken ct = default);

    Task<ApiResponse<int>> MarkAllDoctorSchedulesReadAsync(
        int userId,
        CancellationToken ct = default);

    Task<ApiResponse<bool>> MarkNotificationReadAsync(
        int userId,
        int notificationId,
        CancellationToken ct = default);

    Task<ApiResponse<int>> MarkAllNotificationsReadAsync(
        int userId,
        CancellationToken ct = default);
}