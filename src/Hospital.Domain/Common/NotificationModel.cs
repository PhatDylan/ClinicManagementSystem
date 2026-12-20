namespace Hospital.Domain.Common;

public sealed record NotificationReadModel(
    string Kind,
    int TargetId,
    string Title,
    string Message,
    DateTime? TimeUtc = null,
    string? TimeLabel = null,
    int? AppointmentId = null,
    bool IsTask = true,
    bool IsRead = true,
    int? NotificationId = null
);

public sealed record NotificationAccess(string Role, IReadOnlyCollection<string> Permissions)
{
    public bool Has(string permission)
    {
        return Permissions.Contains(permission, StringComparer.OrdinalIgnoreCase);
    }
}

public sealed record DoctorScheduleAbsenceSubmissionResult(
    bool DateMatchesSchedule,
    int RecipientCount
);