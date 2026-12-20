
using AutoMapper;
using Hospital.Application.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Application.Interfaces;
using Hospital.Domain.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Application.Services;

public sealed class ServiceCatalogService : ServiceBase<Service, ServiceDto, ServiceCreateDto, int>, IServiceCatalogService
{
    private readonly IServiceRepository _catalogRepo;
    private readonly ICacheService _cache;

    private const string ActiveServicesCacheKey = "catalog:services:active";
    private const string ManageServicesCacheKey = "catalog:services:manage";

    public ServiceCatalogService(IRepositoryBase<Service, int> repo, IServiceRepository catalogRepo, IUnitOfWork uow, IMapper mapper, ICacheService cache) : base(repo, uow, mapper)
    {
        _catalogRepo = catalogRepo;
        _cache = cache;
    }

    private async Task InvalidateServiceCacheAsync()
    {
        await _cache.RemoveAsync(ActiveServicesCacheKey);
        await _cache.RemoveAsync(ManageServicesCacheKey);
    }

    public override async Task<ApiResponse<IEnumerable<ServiceDto>>> GetAllAsync()
    {
    
        var cached = await _cache.GetAsync<List<ServiceDto>>(ActiveServicesCacheKey);
        if (cached is not null)
        {
            return ApiResponse<IEnumerable<ServiceDto>>.Ok(
                cached,
                "Lấy danh sách dịch vụ đang hoạt động thành công.");
        }

        // 2. Truy vấn Database
        var services = await Repo.GetAllAsync();

        var activeServices = services
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .ToList();

        var result = Mapper.Map<List<ServiceDto>>(activeServices);

  
        await _cache.SetAsync(ActiveServicesCacheKey, result, TimeSpan.FromMinutes(10));

        return ApiResponse<IEnumerable<ServiceDto>>.Ok(
            result,
            "Lấy danh sách dịch vụ đang hoạt động thành công.");
    }

    public async Task<ApiResponse<IEnumerable<ServiceDto>>> GetManageAsync()
    {
  
        var cached = await _cache.GetAsync<List<ServiceDto>>(ManageServicesCacheKey);
        if (cached is not null)
        {
            return ApiResponse<IEnumerable<ServiceDto>>.Ok(
                cached,
                "Lấy danh sách quản lý dịch vụ thành công.");
        }

  
        var services = await Repo.GetAllAsync();

        var result = Mapper.Map<List<ServiceDto>>(
            services
                .OrderBy(s => s.Name)
                .ToList());

     
        await _cache.SetAsync(ManageServicesCacheKey, result, TimeSpan.FromMinutes(10));

        return ApiResponse<IEnumerable<ServiceDto>>.Ok(
            result,
            "Lấy danh sách quản lý dịch vụ thành công.");
    }

    public override async Task<ApiResponse<ServiceDto>> CreateAsync(ServiceCreateDto dto)
    {
        var validationError = Validate(dto);

        if (validationError is not null)
        {
            return ApiResponse<ServiceDto>.Fail(
                validationError,
                400);
        }

        var name = dto.Name.Trim();

        if (await _catalogRepo.NameExistsAsync(name))
        {
            return ApiResponse<ServiceDto>.Fail(
                "Tên dịch vụ đang hoạt động đã tồn tại.",
                409);
        }

        var service = new Service
        {
            Name = name,
            Description = CleanDescription(dto.Description),
            Price = dto.Price,
            Category = dto.Category,
            RequiresLabResult = CategoryRequiresResult(dto.Category),
            IsActive = true
        };

        try
        {
            await Repo.AddAsync(service);
            await Uow.SaveChangeAsync();
            await InvalidateServiceCacheAsync();

            return ApiResponse<ServiceDto>.Ok(
                Mapper.Map<ServiceDto>(service),
                "Tạo dịch vụ thành công.");
        }
        catch (DbUpdateException ex)
            when (IsUniqueError(ex))
        {
            return ApiResponse<ServiceDto>.Fail(
                "Tên dịch vụ đang hoạt động đã tồn tại.",
                409);
        }
    }

    public override async Task<ApiResponse<ServiceDto>> UpdateAsync(int id, ServiceCreateDto dto)
    {
        if (id <= 0)
        {
            return ApiResponse<ServiceDto>.Fail(
                "Mã dịch vụ không hợp lệ.",
                400);
        }

        var validationError = Validate(dto);

        if (validationError is not null)
        {
            return ApiResponse<ServiceDto>.Fail(
                validationError,
                400);
        }

        var service = await Repo.GetByIdAsync(id);

        if (service is null)
        {
            return ApiResponse<ServiceDto>.Fail(
                "Không tìm thấy dịch vụ.",
                404);
        }

        var name = dto.Name.Trim();

        // Chỉ chặn tên trùng với dịch vụ đang hoạt động.
        if (service.IsActive &&
            await _catalogRepo.NameExistsAsync(name, id))
        {
            return ApiResponse<ServiceDto>.Fail(
                "Tên dịch vụ đang hoạt động đã tồn tại.",
                409);
        }

        var newRequiresLabResult =
            CategoryRequiresResult(dto.Category);

        // Thay đổi logic xét nghiệm hay không.
        var behaviorChanged =
            service.RequiresLabResult !=
            newRequiresLabResult;

        // Phân loại lần đầu dữ liệu cũ thì được phép,
        // nếu không thay đổi hành vi.
        var categoryChanged =
            service.Category != ServiceCategory.Unclassified &&
            service.Category != dto.Category;

        if ((behaviorChanged || categoryChanged) &&
            await _catalogRepo.HasReferencesAsync(id))
        {
            return ApiResponse<ServiceDto>.Fail(
                "Dịch vụ đã có chỉ định hoặc thuộc gói xét nghiệm. " +
                "Không thể thay đổi loại dịch vụ. " +
                "Hãy ngừng sử dụng bản cũ và tạo dịch vụ mới.",
                409);
        }

        service.Name = name;
        service.Description =
            CleanDescription(dto.Description);

        service.Price = dto.Price;

        service.Category = dto.Category;

        service.RequiresLabResult =
            newRequiresLabResult;

        try
        {
            await Uow.SaveChangeAsync();
            await InvalidateServiceCacheAsync();

            return ApiResponse<ServiceDto>.Ok(
                Mapper.Map<ServiceDto>(service),
                "Cập nhật dịch vụ thành công.");
        }
        catch (DbUpdateException ex)
            when (IsUniqueError(ex))
        {
            return ApiResponse<ServiceDto>.Fail(
                "Tên dịch vụ đang hoạt động đã tồn tại.",
                409);
        }
    }

    public override async Task<ApiResponse<bool>> DeleteAsync(int id)
    {
        var service = await Repo.GetByIdAsync(id);

        if (service is null)
        {
            return ApiResponse<bool>.Fail(
                "Không tìm thấy dịch vụ.",
                404);
        }

        if (!service.IsActive)
        {
            return ApiResponse<bool>.Ok(
                true,
                "Dịch vụ đã ngừng hoạt động trước đó.");
        }

        service.IsActive = false;

        await Uow.SaveChangeAsync();

        await InvalidateServiceCacheAsync();

        return ApiResponse<bool>.Ok(
            true,
            "Đã ngừng sử dụng dịch vụ.");
    }

    public async Task<ApiResponse<ServiceDto>> ActivateAsync(int id)
    {
        var service = await Repo.GetByIdAsync(id);

        if (service is null)
        {
            return ApiResponse<ServiceDto>.Fail(
                "Không tìm thấy dịch vụ.",
                404);
        }

        if (service.IsActive)
        {
            return ApiResponse<ServiceDto>.Ok(
                Mapper.Map<ServiceDto>(service),
                "Dịch vụ đang hoạt động.");
        }

        // Không cho kích hoạt nếu đang có
        // dịch vụ khác hoạt động cùng tên.
        if (await _catalogRepo.NameExistsAsync(
            service.Name,
            service.Id))
        {
            return ApiResponse<ServiceDto>.Fail(
                "Đã có dịch vụ đang hoạt động cùng tên. " +
                "Không thể kích hoạt lại dịch vụ này.",
                409);
        }

        service.IsActive = true;

        try
        {
            await Uow.SaveChangeAsync();
            await InvalidateServiceCacheAsync();

            return ApiResponse<ServiceDto>.Ok(
                Mapper.Map<ServiceDto>(service),
                "Kích hoạt lại dịch vụ thành công.");
        }
        catch (DbUpdateException ex)
            when (IsUniqueError(ex))
        {
            return ApiResponse<ServiceDto>.Fail(
                "Tên dịch vụ đang hoạt động đã tồn tại.",
                409);
        }
    }


    private static string? Validate(ServiceCreateDto? dto)
    {
        if (dto is null)
            return "Dữ liệu dịch vụ không hợp lệ.";

        var name = dto.Name?.Trim() ?? "";

        if (name.Length is < 2 or > 150)
            return "Tên dịch vụ phải từ 2 đến 150 ký tự.";

        if (dto.Description?.Length > 500)
            return "Mô tả không được vượt quá 500 ký tự.";

        if (dto.Price < 0 ||
            dto.Price > 9999999999999999.99m)
        {
            return "Giá dịch vụ không hợp lệ.";
        }

        if (dto.Category is not (
            ServiceCategory.Consultation or
            ServiceCategory.Laboratory or
            ServiceCategory.Imaging or
            ServiceCategory.Procedure))
        {
            return "Vui lòng chọn nhóm dịch vụ hợp lệ.";
        }


        return null;
    }

    private static string? CleanDescription(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static bool IsUniqueError(DbUpdateException ex)
    {
        return ex.InnerException is SqlException sql &&
               sql.Number is 2601 or 2627;
    }


    private static bool CategoryRequiresResult(ServiceCategory category)
    {
        return category is ServiceCategory.Laboratory or ServiceCategory.Imaging;
    }

}
