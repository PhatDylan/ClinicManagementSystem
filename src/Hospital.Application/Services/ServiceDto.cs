
using System.ComponentModel.DataAnnotations;
using Hospital.Domain.Enums;

namespace Hospital.Application.Services;

public sealed class ServiceDto
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public ServiceCategory Category { get; set; }

    public bool RequiresLabResult { get; set; }

    public bool IsActive { get; set; }
}

public sealed class ServiceCreateDto
{
    [Required(ErrorMessage = "Vui lòng nhập tên dịch vụ.")]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal Price { get; set; }

    [EnumDataType(typeof(ServiceCategory))]
    public ServiceCategory Category { get; set; } = ServiceCategory.Unclassified;
}
