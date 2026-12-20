
using Hospital.Application.Common;
using Hospital.Domain.Entities;

namespace Hospital.Application.Services;

public interface IServiceCatalogService : IServiceBase<Service, ServiceDto, ServiceCreateDto, int>
{
    // Admin xem toàn bộ, kể cả ngừng hoạt động.
    Task<ApiResponse<IEnumerable<ServiceDto>>> GetManageAsync();

    // Admin mở lại dịch vụ.
    Task<ApiResponse<ServiceDto>> ActivateAsync(int id);
}
