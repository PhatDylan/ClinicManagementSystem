using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class UserNotification : BaseEntity
{
    public int UserId { get; set; }

    public User User { get; set; } = null!;

    public string SnapshotKey { get; set; } = string.Empty;

    public string Kind { get; set; } = string.Empty;

    public int TargetId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public DateTime? TimeUtc { get; set; }

    public string? TimeLabel { get; set; }

    public int? AppointmentId { get; set; }

    public bool IsTask { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public bool IsRead { get; set; }

    public DateTime? ReadAtUtc { get; set; }
}
