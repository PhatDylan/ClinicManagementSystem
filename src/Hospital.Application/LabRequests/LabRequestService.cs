using Hospital.Application.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Application.LabRequests;

public sealed class LabRequestService(
    ILabRequestRepository repo,
    IMedicalRecordRepository medicalRecords
) : ILabRequestService
{
    // ==================== MAP PACKAGE ====================

    private static LabPackageDto MapPackage(LabPackage p)
    {
        var items = p.Items

            .OrderBy(x => x.Service.Name)

            .Select(x => new LabPackageItemDto
            {
                ServiceId = x.ServiceId,

                ServiceName = x.Service.Name,

                ReferencePrice = x.Service.Price
            })

            .ToList();

        return new LabPackageDto
        {
            Id = p.Id,

            Name = p.Name,

            Description = p.Description,

            IsActive = p.IsActive,

            Items = items,

            ReferenceTotal =
                items.Sum(x => x.ReferencePrice)
        };
    }

    // ==================== MAP REQUEST ====================

    private static LabRequestDto MapRequest(LabRequest r)
    {
        return new LabRequestDto
        {
            Id = r.Id,

            RequestKey = r.RequestKey,

            MedicalRecordId = r.MedicalRecordId,

            PatientId =
                r.MedicalRecord.Appointment.PatientId,

            PatientName =
                r.MedicalRecord.Appointment.Patient.FullName,

            DoctorUserId = r.DoctorUserId,

            LabPackageId = r.LabPackageId,

            LabPackageName = r.LabPackage?.Name,

            Notes = r.Notes,

            RequestedAt = DateTime.SpecifyKind(
                r.RequestedAt,
                DateTimeKind.Utc),

            Items = r.ServiceOrders

                .OrderBy(x => x.Id)

                .Select(x => new LabRequestItemDto
                {
                    ServiceOrderId = x.Id,

                    ServiceId = x.ServiceId,

                    ServiceName = x.Service.Name,

                    UnitPrice = x.UnitPrice,

                    Status = x.Status
                })

                .ToList()
        };
    }

    // ==================== GET PACKAGES ====================

    public async Task<ApiResponse<List<LabPackageDto>>>
        GetPackagesAsync(
            CancellationToken ct = default)
    {
        var packages = await repo.GetActivePackagesAsync(ct);

        return ApiResponse<List<LabPackageDto>>.Ok(
            packages.Select(MapPackage).ToList(),
            "Lấy danh sách gói xét nghiệm thành công.");
    }

    // ==================== CREATE PACKAGE ====================

    public async Task<ApiResponse<LabPackageDto>>
        CreatePackageAsync(
            int adminUserId,
            CreateLabPackageDto dto,
            CancellationToken ct = default)
    {
        if (dto is null)
        {
            return ApiResponse<LabPackageDto>.Fail(
                "Dữ liệu gói xét nghiệm không hợp lệ.",
                400);
        }

        var name = dto.Name?.Trim() ?? "";

        var ids = dto.ServiceIds ?? [];

        if (name.Length is < 3 or > 150 ||

            dto.Description?.Length > 500 ||

            ids.Count is < 1 or > 30 ||

            ids.Any(id => id <= 0) ||

            ids.Distinct().Count() != ids.Count)
        {
            return ApiResponse<LabPackageDto>.Fail(
                "Tên gói hoặc danh sách xét nghiệm không hợp lệ.",
                400);
        }

        try
        {
            return await repo.InTransactionAsync(
                async token =>
                {
                    if (!await repo.IsActiveAdminAsync(
                        adminUserId,
                        token))
                    {
                        return ApiResponse<LabPackageDto>.Fail(
                            "Chỉ Admin được cấu hình gói xét nghiệm.",
                            403);
                    }

                    if (await repo.PackageNameExistsAsync(
                        name,
                        token))
                    {
                        return ApiResponse<LabPackageDto>.Fail(
                            "Tên gói xét nghiệm đã tồn tại.",
                            409);
                    }

                    var services = await repo.GetServicesAsync(
                        ids,
                        token);

                    if (services.Count != ids.Count ||

                        services.Any(s =>
                            !s.IsActive ||

                            !s.RequiresLabResult ||

                            s.Category !=
                                ServiceCategory.Laboratory))
                    {
                        return ApiResponse<LabPackageDto>.Fail(
                            "Gói chỉ được chứa các xét nghiệm " +
                            "Laboratory đang hoạt động.",
                            400);
                    }

                    var package = new LabPackage
                    {
                        Name = name,

                        Description = dto.Description?.Trim(),

                        IsActive = true,

                        CreatedAt = DateTime.UtcNow
                    };

                    foreach (var id in ids)
                    {
                        package.Items.Add(
                            new LabPackageItem
                            {
                                ServiceId = id
                            });
                    }

                    await repo.AddPackageAsync(
                        package,
                        token);

                    await repo.SaveChangesAsync(token);

                    var saved = await repo.GetPackageAsync(
                        package.Id,
                        token);

                    if (saved is null)
                    {
                        throw new InvalidOperationException(
                            "Không đọc lại được gói vừa tạo.");
                    }

                    return ApiResponse<LabPackageDto>.Ok(
                        MapPackage(saved),
                        "Tạo gói xét nghiệm thành công.");

                }, ct);
        }
        catch (DbUpdateException ex)
            when (IsUniqueError(ex))
        {
            return ApiResponse<LabPackageDto>.Fail(
                "Gói xét nghiệm hoặc xét nghiệm trong gói bị trùng.",
                409);
        }
        catch (SqlException ex)
            when (ex.Number is 1205 or 2601 or 2627)
        {
            return ApiResponse<LabPackageDto>.Fail(
                "Dữ liệu gói xét nghiệm vừa được cập nhật. " +
                "Vui lòng tải lại.",
                409);
        }
    }

    // ==================== DISABLE PACKAGE ====================

    public async Task<ApiResponse<LabPackageDto>>
        DisablePackageAsync(
            int adminUserId,
            int packageId,
            CancellationToken ct = default)
    {
        if (!await repo.IsActiveAdminAsync(
            adminUserId,
            ct))
        {
            return ApiResponse<LabPackageDto>.Fail(
                "Chỉ Admin được ngừng sử dụng gói xét nghiệm.",
                403);
        }

        var package = await repo.GetPackageAsync(
            packageId,
            ct);

        if (package is null)
        {
            return ApiResponse<LabPackageDto>.Fail(
                "Không tìm thấy gói xét nghiệm.",
                404);
        }

        if (package.IsActive)
        {
            package.IsActive = false;

            await repo.SaveChangesAsync(ct);
        }

        return ApiResponse<LabPackageDto>.Ok(
            MapPackage(package),
            "Đã ngừng sử dụng gói xét nghiệm.");
    }

    // ==================== CREATE LAB REQUEST ====================

    public async Task<ApiResponse<LabRequestDto>>
        CreateRequestAsync(
            int doctorUserId,
            CreateLabRequestDto dto,
            CancellationToken ct = default)
    {
        if (dto is null ||

            dto.RequestKey == Guid.Empty ||

            dto.MedicalRecordId <= 0 ||

            dto.Notes?.Length > 500)
        {
            return ApiResponse<LabRequestDto>.Fail(
                "Thông tin phiếu xét nghiệm không hợp lệ.",
                400);
        }

        var idsFromRequest = dto.ServiceIds ?? [];

        var hasPackage = dto.LabPackageId.HasValue;

        var hasServices = idsFromRequest.Count > 0;

        // Chỉ được chọn gói hoặc danh sách xét nghiệm riêng.

        if (hasPackage == hasServices ||

            (hasPackage && dto.LabPackageId <= 0) ||

            idsFromRequest.Count > 30 ||

            idsFromRequest.Any(id => id <= 0) ||

            idsFromRequest.Distinct().Count() !=
                idsFromRequest.Count)
        {
            return ApiResponse<LabRequestDto>.Fail(
                "Chỉ chọn một gói hoặc danh sách " +
                "xét nghiệm riêng lẻ hợp lệ.",
                400);
        }

        try
        {
            return await repo.InTransactionAsync(
                async token =>
                {
                    // ==================== MEDICAL RECORD ====================

                    var record = await repo.GetMedicalRecordAsync(
                        dto.MedicalRecordId,
                        token);

                    if (record is null)
                    {
                        return ApiResponse<LabRequestDto>.Fail(
                            "Không tìm thấy hồ sơ khám.",
                            404);
                    }

                    // ==================== DOCTOR AUTHORIZATION ====================

                    if (!await repo.IsAssignedDoctorAsync(
                        doctorUserId,
                        record.Id,
                        token))
                    {
                        return ApiResponse<LabRequestDto>.Fail(
                            "Bạn không phải bác sĩ phụ trách hồ sơ.",
                            403);
                    }

                    // ==================== CHECK RECORD STATUS ====================

                    if (record.Status !=
                            MedicalRecordStatus.Draft ||

                        record.Appointment.Status !=
                            AppointmentStatus.InProgress)
                    {
                        return ApiResponse<LabRequestDto>.Fail(
                            "Hồ sơ đã bị khóa hoặc không còn đang khám.",
                            409);
                    }

                    // ==================== CHECK REQUEST KEY ====================

                    var existing = await repo.GetRequestByKeyAsync(
                        dto.RequestKey,
                        token);

                    if (existing is not null)
                    {
                        return ApiResponse<LabRequestDto>.Fail(
                            "Phiếu xét nghiệm đã được tạo. " +
                            "Vui lòng tải lại danh sách.",
                            409);
                    }

                    // ==================== PREVENT DUPLICATE LAB ====================

                    // Không cho tạo thêm phiếu nếu hồ sơ
                    // đã có bất kỳ chỉ định xét nghiệm nào
                    // chưa bị hủy.

                    if (await medicalRecords.HasActiveLabOrdersAsync(
                        record.Id,
                        token))
                    {
                        return ApiResponse<LabRequestDto>.Fail(
                            "Hồ sơ đã có chỉ định xét nghiệm. " +
                            "Vui lòng xem lại lịch sử chỉ định.",
                            409);
                    }

                    // ==================== LOAD SELECTED SERVICES ====================

                    LabPackage? package = null;

                    List<int> selectedIds;

                    if (hasPackage)
                    {
                        package = await repo.GetPackageAsync(
                            dto.LabPackageId!.Value,
                            token);

                        if (package is null ||

                            !package.IsActive ||

                            package.Items.Count == 0)
                        {
                            return ApiResponse<LabRequestDto>.Fail(
                                "Gói xét nghiệm không tồn tại " +
                                "hoặc đã ngừng hoạt động.",
                                404);
                        }

                        selectedIds = package.Items

                            .Select(x => x.ServiceId)

                            .ToList();

                        if (selectedIds.Count > 30 ||

                            selectedIds.Distinct().Count() !=
                                selectedIds.Count)
                        {
                            return ApiResponse<LabRequestDto>.Fail(
                                "Gói có danh sách dịch vụ không hợp lệ.",
                                409);
                        }
                    }
                    else
                    {
                        selectedIds = idsFromRequest;
                    }

                    var services = await repo.GetServicesAsync(
                        selectedIds,
                        token);

                    if (services.Count != selectedIds.Count)
                    {
                        return ApiResponse<LabRequestDto>.Fail(
                            "Có dịch vụ không tồn tại.",
                            400);
                    }

                    // ==================== VALIDATE PACKAGE ====================

                    if (hasPackage &&

                        services.Any(s =>

                            !s.IsActive ||

                            !s.RequiresLabResult ||

                            s.Category !=
                                ServiceCategory.Laboratory))
                    {
                        return ApiResponse<LabRequestDto>.Fail(
                            "Gói có dịch vụ không thuộc nhóm " +
                            "xét nghiệm Laboratory hợp lệ.",
                            409);
                    }

                    // ==================== VALIDATE SINGLE LAB ====================

                    if (!hasPackage &&

                        services.Any(s =>

                            !s.IsActive ||

                            !s.RequiresLabResult ||

                            (
                                s.Category !=
                                    ServiceCategory.Laboratory &&

                                s.Category !=
                                    ServiceCategory.Imaging
                            )))
                    {
                        return ApiResponse<LabRequestDto>.Fail(
                            "Chỉ được chỉ định Laboratory hoặc Imaging " +
                            "đang hoạt động.",
                            400);
                    }

                    // Giữ kiểm tra trùng dịch vụ cũ.

                    if (await repo.HasActiveOrdersAsync(
                        record.Id,
                        selectedIds,
                        token))
                    {
                        return ApiResponse<LabRequestDto>.Fail(
                            "Hồ sơ đã có một hoặc nhiều dịch vụ được chỉ định.",
                            409);
                    }

                    // ==================== CREATE REQUEST ====================

                    var request = new LabRequest
                    {
                        RequestKey = dto.RequestKey,

                        MedicalRecordId = record.Id,

                        DoctorUserId = doctorUserId,

                        LabPackageId = package?.Id,

                        Notes = dto.Notes?.Trim(),

                        RequestedAt = DateTime.UtcNow
                    };

                    // ==================== CREATE SERVICE ORDERS ====================

                    foreach (var service in services.OrderBy(s => s.Id))
                    {
                        request.ServiceOrders.Add(
                            new ServiceOrder
                            {
                                MedicalRecordId = record.Id,

                                ServiceId = service.Id,

                                UnitPrice = service.Price,

                                Status = ServiceOrderStatus.Ordered,

                                OrderedAt = DateTime.UtcNow,

                                Notes = dto.Notes?.Trim()
                            });
                    }

                    await repo.AddRequestAsync(
                        request,
                        token);

                    await repo.SaveChangesAsync(token);

                    // ==================== LOAD SAVED REQUEST ====================

                    var saved = await repo.GetRequestByIdAsync(
                        request.Id,
                        token);

                    if (saved is null)
                    {
                        throw new InvalidOperationException(
                            "Không đọc lại được phiếu xét nghiệm.");
                    }

                    return ApiResponse<LabRequestDto>.Ok(
                        MapRequest(saved),
                        "Tạo phiếu xét nghiệm thành công.");

                }, ct);
        }
        catch (DbUpdateException ex)
            when (IsUniqueError(ex))
        {
            return ApiResponse<LabRequestDto>.Fail(
                "Phiếu hoặc xét nghiệm đã được tạo trước đó. " +
                "Vui lòng tải lại dữ liệu.",
                409);
        }
        catch (SqlException ex)
            when (ex.Number is 1205 or 2601 or 2627)
        {
            return ApiResponse<LabRequestDto>.Fail(
                "Có giao dịch khác đang tạo chỉ định. " +
                "Vui lòng tải lại.",
                409);
        }
    }

    // ==================== GET REQUEST ====================

    public async Task<ApiResponse<LabRequestDto>>
        GetRequestAsync(
            int actorUserId,
            int requestId,
            CancellationToken ct = default)
    {
        var request = await repo.GetRequestByIdAsync(
            requestId,
            ct);

        if (request is null)
        {
            return ApiResponse<LabRequestDto>.Fail(
                "Không tìm thấy phiếu xét nghiệm.",
                404);
        }

        var isDoctor = await repo.IsAssignedDoctorAsync(
            actorUserId,
            request.MedicalRecordId,
            ct);

        var isTechnician = await repo.IsActiveTechnicianAsync(
            actorUserId,
            ct);

        if (!isDoctor && !isTechnician)
        {
            return ApiResponse<LabRequestDto>.Fail(
                "Bạn không có quyền xem phiếu xét nghiệm.",
                403);
        }

        return ApiResponse<LabRequestDto>.Ok(
            MapRequest(request));
    }

    // ==================== GET REQUESTS BY RECORD ====================

    public async Task<ApiResponse<List<LabRequestDto>>>
        GetByMedicalRecordAsync(
            int doctorUserId,
            int medicalRecordId,
            CancellationToken ct = default)
    {
        if (!await repo.IsAssignedDoctorAsync(
            doctorUserId,
            medicalRecordId,
            ct))
        {
            return ApiResponse<List<LabRequestDto>>.Fail(
                "Bạn không có quyền xem hồ sơ này.",
                403);
        }

        var requests = await repo.GetRequestsByRecordAsync(
            medicalRecordId,
            ct);

        return ApiResponse<List<LabRequestDto>>.Ok(
            requests.Select(MapRequest).ToList(),
            "Lấy danh sách phiếu xét nghiệm thành công.");
    }

    // ==================== SQL UNIQUE ERROR ====================

    private static bool IsUniqueError(DbUpdateException ex)
    {
        return ex.InnerException is SqlException sql &&

               sql.Number is 2601 or 2627;
    }
}