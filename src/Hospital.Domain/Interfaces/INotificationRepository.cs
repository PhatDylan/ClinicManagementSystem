using Hospital.Domain.Common;
using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;

public interface INotificationRepository
{
    Task<List<NotificationAccess>> GetAccessAsync(int userId, CancellationToken ct = default);

    Task<List<NotificationReadModel>> GetNotificationsAsync(int userId, NotificationAccess access, CancellationToken ct = default);

    Task AddDoctorScheduleNotificationAsync(
        DoctorScheduleNotification notification,
        CancellationToken ct = default);

    Task<DoctorScheduleAbsenceSubmissionResult?>
        AddDoctorScheduleAbsenceNotificationsAsync(
            int doctorUserId,
            int scheduleId,
            DateOnly requestedDate,
            string reason,
            CancellationToken ct = default);

    Task AddScheduleDispatchNotificationsAsync(
        int? substituteDoctorUserId,
        int? originalDoctorUserId,
        int scheduleId,
        string substituteDoctorName,
        string originalDoctorName,
        string roomName,
        DateOnly date,
        TimeOnly startTime,
        TimeOnly endTime,
        bool recurring,
        IReadOnlyCollection<DoctorScheduleDispatchPatientRecipient>
            patientRecipients,
        CancellationToken ct = default);

    Task AddPatientAppointmentScheduleChangeNotificationAsync(
        int? patientUserId,
        int appointmentId,
        string message,
        CancellationToken ct = default);

    Task AddAppointmentChangeNotificationAsync(
        int? userId,
        int appointmentId,
        string kind,
        string title,
        string message,
        CancellationToken ct = default);

    Task AddReceptionistAppointmentChangeNotificationsAsync(
        int appointmentId,
        string kind,
        string title,
        string message,
        CancellationToken ct = default);

    Task<int> GetUnreadDoctorScheduleNotificationCountAsync(
        int userId,
        CancellationToken ct = default);

    Task<bool> MarkDoctorScheduleNotificationReadAsync(
        int userId,
        int notificationId,
        DateTime readAtUtc,
        CancellationToken ct = default);

    Task<int> MarkAllDoctorScheduleNotificationsReadAsync(
        int userId,
        DateTime readAtUtc,
        CancellationToken ct = default);

    Task<List<UserNotification>> SyncNotificationSnapshotsAsync(
        int userId,
        IReadOnlyCollection<NotificationSnapshot> snapshots,
        CancellationToken ct = default);

    Task<List<UserNotification>> GetNotificationHistoryAsync(
        int userId,
        int limit,
        CancellationToken ct = default);

    Task<int> GetUnreadNotificationCountAsync(
        int userId,
        CancellationToken ct = default);

    Task<bool> MarkNotificationReadAsync(
        int userId,
        int notificationId,
        DateTime readAtUtc,
        CancellationToken ct = default);

    Task<int> MarkAllNotificationsReadAsync(
        int userId,
        DateTime readAtUtc,
        CancellationToken ct = default);
    
    Task AddScheduleNoSubstituteApprovedNotificationsAsync(
    int? originalDoctorUserId,
    int scheduleId,
    string originalDoctorName,
    string roomName,
    DateOnly date,
    TimeOnly startTime,
    TimeOnly endTime,
    int affectedAppointmentCount,
    CancellationToken ct = default);

}