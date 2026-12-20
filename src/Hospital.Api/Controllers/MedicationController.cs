using Hospital.Application.Common;
using Hospital.Application.Pharmacy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]

public sealed class MedicationsController(IPharmacyService service) : ControllerBase
{
    private ObjectResult ToActionResult<T>(ApiResponse<T> response)
    {
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet]
    [Authorize(Policy = "Permission:medications.read")]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        return ToActionResult(await service.GetMedicationsAsync(ct));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "Permission:medications.read")]
    public async Task<IActionResult> GetById(int id)
    {
        return ToActionResult(await service.GetByIdAsync(id));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [Authorize(Policy = "Permission:medications.manage")]
    public async Task<IActionResult> Create([FromBody] CreateMedicationDto dto, CancellationToken ct)
    {
        return ToActionResult(await service.CreateMedicationAsync(dto, ct));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [Authorize(Policy = "Permission:medications.manage")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateMedicationDto dto)
    {
        return ToActionResult(await service.UpdateMedicationAsync(id, dto));
    }
}