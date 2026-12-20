using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Hospital.Application.StaffProfiles;

// ==================== PROFILE RESPONSE ====================

public sealed class StaffProfileDto
{
    public int UserId { get; set; }

    public int? ProfileId { get; set; }

    public string Username { get; set; } = "";

    public string FullName { get; set; } = "";

    public string Role { get; set; } = "";

    public bool IsActive { get; set; }

    public string? Department { get; set; }

    // ==================== CONTACT ====================

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    // ==================== DOCTOR PROFESSIONAL INFORMATION ====================

    public string? Specialty { get; set; }

    public string? Qualification { get; set; }

    public int? YearsOfExperience { get; set; }

    public string? Biography { get; set; }
}

// ==================== UPDATE SELF PROFILE ====================

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class UpdateStaffProfileDto
{
    [JsonRequired]
    [StringLength(20)]
    public string? Phone { get; set; }

    [JsonRequired]
    [EmailAddress]
    [StringLength(100)]
    public string? Email { get; set; }

    private string? _address;

    private string? _biography;

    [StringLength(250)]
    public string? Address
    {
        get => _address;

        set
        {
            _address = value;
            AddressSpecified = true;
        }
    }

    [StringLength(2000)]
    public string? Biography
    {
        get => _biography;

        set
        {
            _biography = value;
            BiographySpecified = true;
        }
    }

    [JsonIgnore]
    public bool AddressSpecified { get; private set; }

    [JsonIgnore]
    public bool BiographySpecified { get; private set; }
}