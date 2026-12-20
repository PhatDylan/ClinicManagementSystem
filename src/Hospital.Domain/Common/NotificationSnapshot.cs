namespace Hospital.Domain.Common;

public sealed record NotificationSnapshot(
    string Key,
    NotificationReadModel Notification
);
