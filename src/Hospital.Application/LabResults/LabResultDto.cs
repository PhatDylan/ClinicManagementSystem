using System.ComponentModel.DataAnnotations;
using Hospital.Domain.Enums;

namespace Hospital.Application.LabResults;


public sealed class CreateLabResultDto
{
    [Range(1, int.MaxValue)]
    public int ServiceOrderId { get; set; }

    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string ResultText { get; set; } = "";
}

public sealed class UpdateLabResultDto
{
    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string ResultText { get; set; } = "";
}

public sealed class LabResultDto
{
    public int Id { get; set; }

    public int ServiceOrderId { get; set; }

    public int MedicalRecordId { get; set; }

    public string ServiceName { get; set; } = "";

    public int? TechnicianUserId { get; set; }

    public string ResultText { get; set; } = "";

    public LabResultStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ConfirmedAt { get; set; }
}