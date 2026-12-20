using Hospital.Domain.Common;

namespace Hospital.Domain.Interfaces;

public interface IFollowUpNotificationRepository
{
    // ==================== NOTIFICATIONS ====================

    Task<List<NotificationReadModel>>
        GetNotificationsAsync(
            int userId,
            NotificationAccess access,
            CancellationToken ct = default);

    // ==================== MAINTENANCE ====================

    Task<FollowUpMaintenanceResult>
        ProcessDueAsync(
            DateTime utcNow,
            CancellationToken ct = default);

    // ==================== EMAIL REMINDER ====================

    Task<FollowUpReminderEmail?> ClaimNextEmailAsync(
        DateTime utcNow,
        CancellationToken ct = default);

    Task<bool> CompleteEmailAsync(
        FollowUpReminderEmail reminder,
        DateTime utcNow,
        CancellationToken ct = default);

    // ==================== MARK AS READ ====================

    Task<bool> MarkReminderReadAsync(
        int userId,
        int appointmentId,
        DateTime reminderAtUtc,
        DateTime utcNow,
        CancellationToken ct = default);
}

// ==================== MAINTENANCE RESULT ====================

public sealed record FollowUpMaintenanceResult(
    int ExpiredCount,
    int ReminderCount,
    IReadOnlyCollection<int> PatientUserIds,
    IReadOnlyCollection<int> DoctorUserIds
)
{
    public bool HasChanges =>
        ExpiredCount > 0 || ReminderCount > 0;
}

// ==================== EMAIL REMINDER DATA ====================

public sealed record FollowUpReminderEmail(
    int AppointmentId,
    string RecipientEmail,
    string DoctorName,
    string? ClinicRoom,
    DateTime AppointmentDateUtc,
    DateTime ReminderAtUtc,
    DateTime AttemptAtUtc,
    int AttemptNumber
);