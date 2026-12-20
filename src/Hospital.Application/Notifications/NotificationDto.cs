namespace Hospital.Application.Notifications;

public sealed class NotificationDto
{
    public string Id { get; set; } = "";

    public int? NotificationId { get; set; }

    public string Kind { get; set; } = "";

    public int TargetId { get; set; }

    public string Title { get; set; } = "";

    public string Message { get; set; } = "";

    public string Url { get; set; } = "";

    public DateTime? TimeUtc { get; set; }

    public string? TimeLabel { get; set; }

    public bool IsTask { get; set; }

    public bool IsRead { get; set; } = true;
}

public sealed class NotificationInboxDto
{
    public List<NotificationDto> Pending { get; set; } = [];

    public List<NotificationDto> Information { get; set; } = [];

    public int PendingCount => Pending.Count;

    public int UnreadScheduleCount { get; set; }

    public int UnreadPersistentCount { get; set; }

    public int UnreadNotificationCount { get; set; }
}