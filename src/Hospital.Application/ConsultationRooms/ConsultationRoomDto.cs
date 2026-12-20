using System.ComponentModel.DataAnnotations;

namespace Hospital.Application.ConsultationRooms;

public sealed class ConsultationRoomDto
{
    public int Id { get; set; }

    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public string? Location { get; set; }

    public string DisplayName { get; set; } = "";

    public bool IsActive { get; set; }
}

public sealed class CreateConsultationRoomDto
{
    [Required(ErrorMessage = "Vui lòng nhập mã phòng.")]
    [StringLength(30)]
    [RegularExpression(
        @"^[A-Za-z0-9][A-Za-z0-9_-]{0,29}$",
        ErrorMessage = "Mã phòng không hợp lệ.")]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập tên phòng.")]
    [StringLength(100)]
    public string Name { get; set; } = "";

    [StringLength(100)]
    public string? Location { get; set; }
}

public sealed class UpdateConsultationRoomDto
{
    [Required(ErrorMessage = "Vui lòng nhập tên phòng.")]
    [StringLength(100)]
    public string Name { get; set; } = "";

    [StringLength(100)]
    public string? Location { get; set; }
}

public sealed class RoomAvailabilityDto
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