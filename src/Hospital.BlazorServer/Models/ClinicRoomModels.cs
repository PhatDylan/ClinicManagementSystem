using System.Text.Json.Serialization;

namespace Hospital.BlazorServer.Models;

// ==================== CONSULTATION ROOM ====================

public sealed class ClinicRoomRow
{
    public int Id { get; set; }

    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public string? Location { get; set; }

    public string DisplayName { get; set; } = "";

    public bool IsActive { get; set; }
}

// ==================== ROOM AVAILABILITY ====================

public sealed class ClinicRoomAvailabilityRow
{
    public int Id { get; set; }

    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public string? Location { get; set; }

    public string DisplayName { get; set; } = "";

    public bool IsAvailable { get; set; }

    public string? ConflictDoctorName { get; set; }

    public int? ConflictScheduleId { get; set; }

    public TimeOnly? ConflictStartTime { get; set; }

    public TimeOnly? ConflictEndTime { get; set; }
}

// ==================== DOCTOR ====================

public sealed class ClinicScheduleDoctorRow
{
    public int Id { get; set; }

    public string FullName { get; set; } = "";

    public string Specialty { get; set; } = "";

    public bool IsActive { get; set; }
}

// ==================== DOCTOR SCHEDULE ====================

public sealed class ClinicScheduleRow
{
    public int Id { get; set; }

    public int DoctorId { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public bool IsActive { get; set; }

    public int? ConsultationRoomId { get; set; }

    public string? ClinicRoom { get; set; }

    // public DateOnly? EffectiveFrom { get; set; }

    public bool IsSubstitute { get; set; }
    public DateOnly? SubstituteDate { get; set; }

}

// ==================== APPOINTMENT SLOT ====================

public sealed class ClinicBookingSlotRow
{
    public DateOnly Date { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public DateTimeOffset AppointmentDate { get; set; }

    public int DoctorScheduleId { get; set; }

    public int ConsultationRoomId { get; set; }

    public string DoctorClinicRoom { get; set; } = "";

    public int DoctorId { get; set; }

    public string DoctorName { get; set; } = "";

    public bool IsSubstitute { get; set; }

    public int DurationMinutes { get; set; } = 30;
}

// ==================== AVAILABLE DATE ====================

public sealed class ClinicBookingDateRow
{
    public DateOnly Date { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public DayOfWeek DayOfWeek { get; set; }

    public List<ClinicBookingSlotRow> AvailableSlots { get; set; } = [];
}

// ==================== BOOKING AVAILABILITY ====================

public sealed class ClinicBookingAvailabilityRow
{
    public int DoctorId { get; set; }

    public string DoctorName { get; set; } = "";

    public string DoctorSpecialty { get; set; } = "";

    public DateOnly FromDate { get; set; }

    public DateOnly ToDate { get; set; }

    public int DurationMinutes { get; set; } = 30;

    public List<ClinicScheduleRow> Schedules { get; set; } = [];

    public List<ClinicBookingDateRow> Dates { get; set; } = [];
}

// ==================== BOOKABLE SERVICE ====================

public sealed class ClinicBookableServiceRow
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string? Description { get; set; }

    public decimal Price { get; set; }
}

// ==================== ROOM HISTORY ====================

public enum ClinicRoomHistoryType
{
    Booking = 1,
    FollowUpConfirmed = 2,
    Rescheduled = 3
}

public sealed class ClinicRoomHistoryRow
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }

    public int DoctorScheduleId { get; set; }

    public int ConsultationRoomId { get; set; }

    public string ClinicRoomSnapshot { get; set; } = "";

    public DateTimeOffset AppointmentDateUtc { get; set; }

    public DateTimeOffset RecordedAtUtc { get; set; }

    public int? ChangedByUserId { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ClinicRoomHistoryType ChangeType { get; set; }
}

// ==================== UI HELPERS ====================

public static class ClinicRoomUi
{
    public static readonly TimeSpan VietnamOffset =
        TimeSpan.FromHours(7);

    public static string DayLabel(DayOfWeek day) =>
        day switch
        {
            DayOfWeek.Monday => "Thứ Hai",
            DayOfWeek.Tuesday => "Thứ Ba",
            DayOfWeek.Wednesday => "Thứ Tư",
            DayOfWeek.Thursday => "Thứ Năm",
            DayOfWeek.Friday => "Thứ Sáu",
            DayOfWeek.Saturday => "Thứ Bảy",
            DayOfWeek.Sunday => "Chủ Nhật",
            _ => "Không xác định"
        };

    public static string FormatDate(DateTimeOffset date) =>
        date.ToOffset(VietnamOffset)
            .ToString("dd/MM/yyyy - HH:mm");

    public static string DisplaySnapshot(string? room) =>
        string.IsNullOrWhiteSpace(room)
            ? "Chưa lưu thông tin phòng"
            : room;

    public static string DisplayScheduleRoom(string? room) =>
        string.IsNullOrWhiteSpace(room)
            ? "Chưa phân phòng"
            : room;

    public static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
}