using System.ComponentModel.DataAnnotations;

namespace Hospital.Application.Doctors;

public sealed class DoctorDto
{
    public int Id { get; set; }

    public int? UserId { get; set; }

    public string FullName { get; set; } = "";

    public string Specialty { get; set; } = "";

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? ClinicRoom { get; set; }

    public bool IsActive { get; set; }
}

// ==================== CREATE DOCTOR ====================

public sealed class CreateDoctorDto
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100)]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập chuyên khoa.")]
    [StringLength(100)]
    public string Specialty { get; set; } = "";

    [StringLength(20)]
    public string? Phone { get; set; }

    [EmailAddress]
    [StringLength(100)]
    public string? Email { get; set; }

    [StringLength(100,
        ErrorMessage = "Phòng khám tối đa 100 ký tự.")]
    public string? ClinicRoom { get; set; }
}

// ==================== UPDATE DOCTOR ====================

public sealed class UpdateDoctorDto
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100)]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập chuyên khoa.")]
    [StringLength(100)]
    public string Specialty { get; set; } = "";

    [StringLength(20)]
    public string? Phone { get; set; }

    [EmailAddress]
    [StringLength(100)]
    public string? Email { get; set; }

    [StringLength(100,
        ErrorMessage = "Phòng khám tối đa 100 ký tự.")]
    public string? ClinicRoom { get; set; }
}

// ==================== DOCTOR PERSONAL ROOM ====================

public sealed class DoctorClinicRoomDto
{
    public int DoctorId { get; set; }

    public string? ClinicRoom { get; set; }
}