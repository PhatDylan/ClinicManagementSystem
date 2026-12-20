using Hospital.Application.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;
using Hospital.Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Application.ServiceOrders;

public sealed class ServiceOrderService(
    IServiceOrderRepository repo,
    IMedicalRecordRepository medicalRecords
) : IServiceOrderService
{
    // ==================== MAPPING ====================

    private static ServiceOrderDto Map(ServiceOrder order) => new()
    {
        Id = order.Id,

        MedicalRecordId = order.MedicalRecordId,

        ServiceId = order.ServiceId,

        ServiceName = order.Service.Name,

        RequiresLabResult = order.Service.RequiresLabResult,

        UnitPrice = order.UnitPrice,

        Status = order.Status,

        OrderedAt = DateTime.SpecifyKind(
            order.OrderedAt,
            DateTimeKind.Utc),

        Notes = order.Notes,

        LabRequestId = order.LabRequestId
    };

    private static bool IsRecordEditable(MedicalRecord record)
    {
        return record.Status == MedicalRecordStatus.Draft &&

               record.Appointment.Status ==
                   AppointmentStatus.InProgress;
    }

    // ==================== CREATE SERVICE ORDER ====================

    public async Task<ApiResponse<ServiceOrderDto>>
        CreateOrderAsync(
            int doctorUserId,
            CreateServiceOrderDto dto,
            CancellationToken ct = default)
    {
        if (dto is null ||

            dto.MedicalRecordId <= 0 ||

            dto.ServiceId <= 0)
        {
            return ApiResponse<ServiceOrderDto>.Fail(
                "Thông tin chỉ định không hợp lệ.",
                400);
        }

        if (dto.Notes?.Length > 500)
        {
            return ApiResponse<ServiceOrderDto>.Fail(
                "Ghi chú tối đa 500 ký tự.",
                400);
        }

        try
        {
            return await repo.InTransactionAsync(async token =>
            {
                var record = await repo.GetMedicalRecordAsync(
                    dto.MedicalRecordId,
                    token);

                if (record is null)
                {
                    return ApiResponse<ServiceOrderDto>.Fail(
                        "Không tìm thấy hồ sơ khám.",
                        404);
                }

                // ==================== AUTHORIZATION ====================

                if (!await repo.IsAssignedDoctorAsync(
                    doctorUserId,
                    record.Id,
                    token))
                {
                    return ApiResponse<ServiceOrderDto>.Fail(
                        "Bạn không phải bác sĩ được phân công.",
                        403);
                }

                // ==================== RECORD STATUS ====================

                if (!IsRecordEditable(record))
                {
                    return ApiResponse<ServiceOrderDto>.Fail(
                        "Hồ sơ đã bị khóa hoặc không còn đang khám. " +
                        "Không thể tạo thêm chỉ định.",
                        409);
                }

                // ==================== LOAD SERVICE ====================

                var service = await repo.GetServiceAsync(
                    dto.ServiceId,
                    token);

                if (service is null || !service.IsActive)
                {
                    return ApiResponse<ServiceOrderDto>.Fail(
                        "Dịch vụ không tồn tại hoặc đã ngừng hoạt động.",
                        404);
                }

                // ==================== CHECK DUPLICATE SERVICE ====================

                if (await repo.HasActiveOrderAsync(
                    record.Id,
                    service.Id,
                    token))
                {
                    return ApiResponse<ServiceOrderDto>.Fail(
                        "Dịch vụ đã được chỉ định cho lượt khám này.",
                        409);
                }

                // ==================== CHECK DUPLICATE LAB ====================

                // Nếu là xét nghiệm, kiểm tra xem toàn bộ hồ sơ
                // đã có đợt chỉ định xét nghiệm chưa.
                //
                // Dịch vụ thông thường vẫn được chỉ định
                // theo từng dịch vụ riêng.

                if (service.RequiresLabResult &&

                    await medicalRecords.HasActiveLabOrdersAsync(
                        record.Id,
                        token))
                {
                    return ApiResponse<ServiceOrderDto>.Fail(
                        "Hồ sơ đã có chỉ định xét nghiệm. " +
                        "Không thể tạo thêm phiếu xét nghiệm mới.",
                        409);
                }

                // ==================== CREATE ====================

                var order = new ServiceOrder
                {
                    MedicalRecordId = record.Id,

                    ServiceId = service.Id,

                    UnitPrice = service.Price,

                    Notes = dto.Notes?.Trim(),

                    Status = ServiceOrderStatus.Ordered,

                    OrderedAt = DateTime.UtcNow
                };

                // Không gán Service = service để tránh
                // EF Core insert lại Service.

                await repo.AddOrderAsync(order, token);

                await repo.SaveChangesAsync(token);

                var result = new ServiceOrderDto
                {
                    Id = order.Id,

                    MedicalRecordId = order.MedicalRecordId,

                    ServiceId = order.ServiceId,

                    ServiceName = service.Name,

                    RequiresLabResult =
                        service.RequiresLabResult,

                    UnitPrice = order.UnitPrice,

                    Status = order.Status,

                    OrderedAt = DateTime.SpecifyKind(
                        order.OrderedAt,
                        DateTimeKind.Utc),

                    Notes = order.Notes,

                    LabRequestId = order.LabRequestId
                };

                return ApiResponse<ServiceOrderDto>.Ok(
                    result,

                    service.RequiresLabResult
                        ? "Đã tạo chỉ định xét nghiệm/chẩn đoán."
                        : "Đã tạo chỉ định dịch vụ.");

            }, ct);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sql &&
                  sql.Number is 2601 or 2627)
        {
            return ApiResponse<ServiceOrderDto>.Fail(
                "Chỉ định đã được tạo bởi một yêu cầu khác.",
                409);
        }
        catch (SqlException ex)
            when (ex.Number is 1205 or 2601 or 2627)
        {
            return ApiResponse<ServiceOrderDto>.Fail(
                "Dữ liệu chỉ định vừa thay đổi. Vui lòng tải lại.",
                409);
        }
    }

    // ==================== GET ORDERS BY RECORD ====================

    public async Task<ApiResponse<List<ServiceOrderDto>>>
        GetOrdersByMedicalRecordAsync(
            int doctorUserId,
            int medicalRecordId,
            CancellationToken ct = default)
    {
        if (!await repo.IsAssignedDoctorAsync(
            doctorUserId,
            medicalRecordId,
            ct))
        {
            return ApiResponse<List<ServiceOrderDto>>.Fail(
                "Không có quyền xem chỉ định của hồ sơ này.",
                403);
        }

        var orders = await repo.GetOrdersByRecordAsync(
            medicalRecordId,
            ct);

        return ApiResponse<List<ServiceOrderDto>>.Ok(
            orders.Select(Map).ToList());
    }

    // ==================== TECHNICIAN PENDING ORDERS ====================

    public async Task<ApiResponse<List<ServiceOrderDto>>>
        GetPendingOrdersAsync(
            int technicianUserId,
            CancellationToken ct = default)
    {
        if (!await repo.IsActiveTechnicianAsync(
            technicianUserId,
            ct))
        {
            return ApiResponse<List<ServiceOrderDto>>.Fail(
                "Tài khoản không phải Technician hợp lệ.",
                403);
        }

        var orders = await repo.GetPendingLabOrdersAsync(
            technicianUserId,
            ct);

        return ApiResponse<List<ServiceOrderDto>>.Ok(
            orders.Select(Map).ToList(),
            "Lấy danh sách xét nghiệm chờ thực hiện thành công.");
    }

    // ==================== COMPLETE NON-LAB ====================

    public async Task<ApiResponse<ServiceOrderDto>>
        CompleteNonLabAsync(
            int doctorUserId,
            int serviceOrderId,
            CancellationToken ct = default)
    {
        return await repo.InTransactionAsync(async token =>
        {
            var order = await repo.GetOrderAsync(
                serviceOrderId,
                token);

            if (order is null)
            {
                return ApiResponse<ServiceOrderDto>.Fail(
                    "Không tìm thấy chỉ định dịch vụ.",
                    404);
            }

            if (!await repo.IsAssignedDoctorAsync(
                doctorUserId,
                order.MedicalRecordId,
                token))
            {
                return ApiResponse<ServiceOrderDto>.Fail(
                    "Bạn không phải bác sĩ được phân công.",
                    403);
            }

            if (!IsRecordEditable(order.MedicalRecord))
            {
                return ApiResponse<ServiceOrderDto>.Fail(
                    "Hồ sơ khám đã bị khóa hoặc không còn đang khám.",
                    409);
            }

            if (order.Service.RequiresLabResult)
            {
                return ApiResponse<ServiceOrderDto>.Fail(
                    "Dịch vụ này yêu cầu kết quả xét nghiệm. " +
                    "Phải hoàn thành qua quy trình Technician.",
                    409);
            }

            if (order.Status != ServiceOrderStatus.Ordered &&

                order.Status != ServiceOrderStatus.InProgress)
            {
                return ApiResponse<ServiceOrderDto>.Fail(
                    "Chỉ định không ở trạng thái có thể hoàn thành.",
                    409);
            }

            order.Status = ServiceOrderStatus.Completed;

            await repo.SaveChangesAsync(token);

            return ApiResponse<ServiceOrderDto>.Ok(
                Map(order),
                "Đã xác nhận hoàn thành dịch vụ.");

        }, ct);
    }

    // ==================== CANCEL ORDER ====================

    public async Task<ApiResponse<ServiceOrderDto>> CancelOrderAsync(
        int doctorUserId,
        int serviceOrderId,
        CancellationToken ct = default)
    {
        return await repo.InTransactionAsync(async token =>
        {
            var order = await repo.GetOrderAsync(
                serviceOrderId,
                token);

            if (order is null)
            {
                return ApiResponse<ServiceOrderDto>.Fail(
                    "Không tìm thấy chỉ định.",
                    404);
            }

            if (!await repo.IsAssignedDoctorAsync(
                doctorUserId,
                order.MedicalRecordId,
                token))
            {
                return ApiResponse<ServiceOrderDto>.Fail(
                    "Bạn không phải bác sĩ được phân công.",
                    403);
            }

            if (!IsRecordEditable(order.MedicalRecord))
            {
                return ApiResponse<ServiceOrderDto>.Fail(
                    "Hồ sơ khám đã bị khóa. " +
                    "Không thể hủy chỉ định.",
                    409);
            }

            if (order.Status != ServiceOrderStatus.Ordered ||

                order.LabResult is not null)
            {
                return ApiResponse<ServiceOrderDto>.Fail(
                    "Dịch vụ đã bắt đầu hoặc đã có kết quả. " +
                    "Không thể hủy bằng chức năng này.",
                    409);
            }

            order.Status = ServiceOrderStatus.Cancelled;

            await repo.SaveChangesAsync(token);

            return ApiResponse<ServiceOrderDto>.Ok(
                Map(order),
                "Đã hủy chỉ định dịch vụ.");

        }, ct);
    }

    // ==================== TECHNICIAN DASHBOARD ====================

    public async Task<ApiResponse<TechnicianDashboardDto>>
        GetTechnicianDashboardAsync(
            int technicianUserId,
            CancellationToken ct = default)
    {
        if (!await repo.IsActiveTechnicianAsync(
            technicianUserId,
            ct))
        {
            return ApiResponse<TechnicianDashboardDto>.Fail(
                "Tài khoản kỹ thuật viên không hợp lệ.",
                403);
        }

        // ==================== VIETNAM DATE ====================

        var todayVietnam = DateTimeOffset.UtcNow

            .ToOffset(TimeSpan.FromHours(7))

            .Date;

        var fromUtc = DateTime.SpecifyKind(
            todayVietnam.AddHours(-7),
            DateTimeKind.Utc);

        var toUtc = fromUtc.AddDays(1);

        // ==================== LOAD DASHBOARD DATA ====================

        var orders = await repo.GetDashboardLabOrdersAsync(
            fromUtc,
            toUtc,
            technicianUserId,
            ct);

        var todayOrders = orders

            .Where(o =>

                o.OrderedAt >= fromUtc &&

                o.OrderedAt < toUtc)

            .ToList();

        // Một LabRequest có thể chứa nhiều ServiceOrder.
        // Các chỉ định cũ không có LabRequestId được
        // tính thành công việc riêng.

        var todayRequestCount = todayOrders

            .Select(o =>
                o.LabRequestId.HasValue
                    ? $"REQUEST:{o.LabRequestId.Value}"
                    : $"LEGACY:{o.Id}")

            .Distinct()

            .Count();

        // ==================== WAITING ORDERS ====================

        var waitingOrders = orders

            .Where(o =>

                o.MedicalRecord.Status ==
                    MedicalRecordStatus.Draft &&

                o.MedicalRecord.Appointment.Status ==
                    AppointmentStatus.InProgress &&

                (
                    o.Status == ServiceOrderStatus.Ordered ||

                    (
                        o.Status == ServiceOrderStatus.InProgress &&

                        o.LabResult is not null &&

                        o.LabResult.Status == LabResultStatus.Draft &&

                        o.LabResult.TechnicianUserId ==
                            technicianUserId
                    )
                ))

            .OrderByDescending(o => o.OrderedAt)

            .ThenByDescending(o => o.Id)

            .ToList();

        // ==================== CONFIRMED TODAY ====================

        var confirmedToday =
            await repo.CountConfirmedResultsAsync(
                fromUtc,
                toUtc,
                ct);

        // ==================== MAPPING ====================

        var result = new TechnicianDashboardDto
        {
            TodayRequestCount = todayRequestCount,

            WaitingCount = waitingOrders.Count,

            ConfirmedTodayCount = confirmedToday,

            PendingOrders = waitingOrders

                .Take(7)

                .Select(o => new TechnicianDashboardOrderDto
                {
                    ServiceOrderId = o.Id,

                    LabRequestId = o.LabRequestId,

                    MedicalRecordId = o.MedicalRecordId,

                    PatientName =
                        o.MedicalRecord.Appointment.Patient.FullName,

                    DoctorName =
                        o.MedicalRecord.Appointment.Doctor.FullName,

                    ServiceName = o.Service.Name,

                    OrderedAt = DateTime.SpecifyKind(
                        o.OrderedAt,
                        DateTimeKind.Utc),

                    Status = o.Status.ToString()
                })

                .ToList()
        };

        return ApiResponse<TechnicianDashboardDto>.Ok(
            result,
            "Lấy thống kê kỹ thuật viên thành công.");
    }
}