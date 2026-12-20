using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class DoctorScheduleNotification : BaseEntity
{
    public int DoctorUserId { get; set; }

    public User DoctorUser { get; set; } = null!;

    public int DoctorScheduleId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public bool IsRead { get; set; }

    public DateTime? ReadAtUtc { get; set; }
}
