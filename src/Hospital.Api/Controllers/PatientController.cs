using System.Security.Claims;
using Hospital.Application.Common;
using Hospital.Application.Patients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class PatientsController(
    IPatientService service) : ControllerBase
{
    private ObjectResult ToActionResult<T>(
        ApiResponse<T> response)
    {
        return StatusCode(response.StatusCode, response);
    }

    private int? GetCurrentUserId()
    {
        var subject = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(subject, out var id)
            ? id
            : null;
    }

    [HttpGet]
    [Authorize(Policy = "Permission:patients.read_basic")]
    public async Task<IActionResult> GetPaged(
        [FromQuery] string? keyword,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        return ToActionResult(
            await service.GetPagedAsync(
                keyword,
                page,
                pageSize,
                ct));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "Permission:patients.read_basic")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken ct)
    {
        return ToActionResult(
            await service.GetByIdAsync(id, ct));
    }

    [HttpPost]
    [Authorize(Policy = "Permission:patients.create")]
    public async Task<IActionResult> Create(
        [FromBody] CreatePatientDto dto,
        CancellationToken ct)
    {
        return ToActionResult(
            await service.CreateAsync(dto, ct));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "Permission:patients.update")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdatePatientDto dto,
        CancellationToken ct)
    {
        return ToActionResult(
            await service.UpdateAsync(id, dto, ct));
    }

    // ==================== GET MY PROFILE ====================

    [HttpGet("me")]
    [Authorize(Roles = "Patient")]
    public async Task<IActionResult> GetMe(
        CancellationToken ct)
    {
        var userId = GetCurrentUserId();

        if (userId is null)
        {
            return ToActionResult(
                ApiResponse<object>.Fail(
                    "Token không hợp lệ.",
                    401));
        }

        return ToActionResult(
            await service.GetMyProfileAsync(
                userId.Value,
                ct));
    }

    // ==================== UPDATE MY PROFILE ====================

    [HttpPut("me")]
    [Authorize(Roles = "Patient")]
    public async Task<IActionResult> UpdateMe(
        [FromBody] UpdateMyPatientDto dto,
        CancellationToken ct)
    {
        var userId = GetCurrentUserId();

        if (userId is null)
        {
            return ToActionResult(
                ApiResponse<object>.Fail(
                    "Token không hợp lệ.",
                    401));
        }

        return ToActionResult(
            await service.UpdateMyProfileAsync(
                userId.Value,
                dto,
                ct));
    }

    // ==================== LINK ACCOUNT ====================

    [HttpPost("{patientId:int}/link-account")]
    [Authorize(Policy = "Permission:patients.update")]
    public async Task<IActionResult> LinkAccount(
        int patientId,
        [FromBody] LinkPatientAccountDto dto,
        CancellationToken ct)
    {
        var actorId = GetCurrentUserId();

        if (actorId is null)
        {
            return ToActionResult(
                ApiResponse<object>.Fail(
                    "Token không hợp lệ.",
                    401));
        }

        var response =
            await service.LinkPatientAccountAsync(
                patientId,
                actorId.Value,
                dto,
                ct);

        return ToActionResult(response);
    }
}