using System.ComponentModel.DataAnnotations;

namespace Hospital.Api.Models.Notifications;

/// <summary>Payload for notifying staff that a doctor is unavailable for one scheduled shift.</summary>
public sealed record SubmitDoctorScheduleAbsenceRequest
{
    /// <summary>The active weekly schedule being reported.</summary>
    [Range(1, int.MaxValue)]
    public required int DoctorScheduleId { get; init; }

    /// <summary>The specific calendar date when the doctor is unavailable.</summary>
    [Required]
    public required DateOnly RequestedDate { get; init; }

    /// <summary>The doctor's reason for reporting the absence.</summary>
    [Required]
    [StringLength(500, MinimumLength = 2)]
    public required string Reason { get; init; }
}
