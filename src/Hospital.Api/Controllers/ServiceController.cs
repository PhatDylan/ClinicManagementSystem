using Hospital.Application.Common;
using Hospital.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ServicesController(
    IServiceCatalogService service
) : ControllerBase
{
    private ObjectResult ToActionResult<T>(ApiResponse<T> response)
    {
        return StatusCode(response.StatusCode, response);
    }


    [HttpGet]
    [Authorize(Policy = "Permission:services.read")]
    public async Task<IActionResult> GetAll()
    {
        return ToActionResult(await service.GetAllAsync());
    }



    [HttpGet("manage")]
    [Authorize(Roles = "Admin")]
    [Authorize(Policy = "Permission:services.manage")]
    public async Task<IActionResult> GetManage()
    {
        return ToActionResult(await service.GetManageAsync());
    }


    [HttpGet("{id:int}")]
    [Authorize(Policy = "Permission:services.read")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await service.GetByIdAsync(id);

        if (result.Success &&
            result.Data is { IsActive: false } &&
            !User.IsInRole("Admin"))
        {
            return ToActionResult(ApiResponse<ServiceDto>.Fail("Dịch vụ đã ngừng hoạt động.", 404));
        }

        return ToActionResult(result);
    }


    [HttpPost]
    [Authorize(Roles = "Admin")]
    [Authorize(Policy = "Permission:services.manage")]
    public async Task<IActionResult> Create([FromBody] ServiceCreateDto dto)
    {
        return ToActionResult(await service.CreateAsync(dto));
    }


    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [Authorize(Policy = "Permission:services.manage")]
    public async Task<IActionResult> Update(int id, [FromBody] ServiceCreateDto dto)
    {
        return ToActionResult(await service.UpdateAsync(id, dto));
    }


    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [Authorize(Policy = "Permission:services.manage")]
    public async Task<IActionResult> Delete(int id)
    {
        return ToActionResult(await service.DeleteAsync(id));
    }

    [HttpPatch("{id:int}/deactivate")]
    [Authorize(Roles = "Admin")]
    [Authorize(Policy = "Permission:services.manage")]
    public async Task<IActionResult> Deactivate(int id)
    {
        return ToActionResult(await service.DeleteAsync(id));
    }

    [HttpPatch("{id:int}/activate")]
    [Authorize(Roles = "Admin")]
    [Authorize(Policy = "Permission:services.manage")]
    public async Task<IActionResult> Activate(int id)
    {
        return ToActionResult(await service.ActivateAsync(id));
    }
}
