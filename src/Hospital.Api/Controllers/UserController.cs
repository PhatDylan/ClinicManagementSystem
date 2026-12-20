using System.Security.Claims;
using Hospital.Application.Common;
using Hospital.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]

public sealed class UsersController(IUserManagementService service) : ControllerBase
{
    private ObjectResult ToActionResult<T>(ApiResponse<T> response)
    {
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet]
    [Authorize(Policy = "Permission:users.read")]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        return ToActionResult(await service.GetAllAsync(ct));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "Permission:users.read")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        return ToActionResult(await service.GetByIdAsync(id, ct));
    }

    [HttpPost]
    [Authorize(Policy = "Permission:users.create")]
    public async Task<IActionResult> Create([FromBody] CreateUserDto dto, CancellationToken ct)
    {
        return ToActionResult(await service.CreateAsync(dto, ct));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "Permission:users.update")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateUserDto dto, CancellationToken ct)
    {
        return ToActionResult(await service.UpdateAsync(id, dto, ct));
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Policy = "Permission:users.lock")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateUserStatusDto dto, CancellationToken ct)
    {
        var subject = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(subject, out var actorId))
        {
            return ToActionResult(ApiResponse<object>.Fail("Token không hợp lệ.", 401));
        }

        return ToActionResult(await service.UpdateStatusAsync(id, actorId, dto, ct));
    }
}