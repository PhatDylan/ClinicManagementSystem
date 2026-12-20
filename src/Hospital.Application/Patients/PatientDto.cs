using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Hospital.Application.Patients;

// ==================== PASSWORD VALIDATION ====================

[AttributeUsage(AttributeTargets.Property)]
public sealed class PatientPasswordAttribute : ValidationAttribute
{
    public PatientPasswordAttribute()
    {
        ErrorMessage =
            "Mật khẩu phải có ít nhất 12 ký tự " +
            "và không vượt quá 72 byte UTF-8.";
    }

    public override bool IsValid(object? value)
    {
        if (value is null)
            return true;

        if (value is not string password)
            return false;

        return !string.IsNullOrWhiteSpace(password) &&
               password.Length >= 12 &&
               Encoding.UTF8.GetByteCount(password) <= 72;
    }
}

// ==================== PATIENT DTO ====================

public class PatientDto
{
    public int Id { get; set; }

    public int? UserId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public DateTime DateOfBirth { get; set; }

    public string Gender { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }
}

// ==================== CREATE PATIENT ====================

public class CreatePatientDto
{
    [Required]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public DateTime? DateOfBirth { get; set; }

    [Required]
    public string Gender { get; set; } = string.Empty;

    [RegularExpression(@"^\+?[0-9]{9,15}$")]
    public string? Phone { get; set; }

    [EmailAddress]
    [StringLength(100)]
    public string? Email { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }
}

// ==================== UPDATE PATIENT ====================

public class UpdatePatientDto : CreatePatientDto
{
}

// ==================== PATIENT SIGNUP ====================

public class PatientSignUpDto : CreatePatientDto
{
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [PatientPassword]
    public string Password { get; set; } = string.Empty;
}

// ==================== UPDATE MY PROFILE ====================

public class UpdateMyPatientDto
{
    [RegularExpression(@"^\+?[0-9]{9,15}$")]
    public string? Phone { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }
}

// ==================== LINK PATIENT ACCOUNT ====================

public sealed class LinkPatientAccountDto
{
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [PatientPassword]
    public string Password { get; set; } = string.Empty;
}

public sealed class LinkedPatientAccountDto
{
    public int PatientId { get; set; }

    public int UserId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string RoleName { get; set; } = "Patient";
}

// ==================== PAGINATION ====================

public class PagedResult<T>
{
    public List<T> Items { get; set; } = [];

    public int TotalItems { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalPages =>
        (int)Math.Ceiling((double)TotalItems / PageSize);
}