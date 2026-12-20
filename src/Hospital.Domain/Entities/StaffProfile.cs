using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class StaffProfile : BaseEntity
{
    public int UserId { get; set; }

    public User User { get; set; } = null!;

    public string FullName { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string? Email { get; set; }

    // ==================== NEW ====================

    public string? Address { get; set; }

    public string? Department { get; set; }

    // ==================== STATUS ====================

    public bool IsActive { get; set; } = true;
}