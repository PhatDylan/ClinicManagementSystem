using Hospital.Application.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;

namespace Hospital.Application.LabResults;

public sealed class LabResultService(
    ILabResultRepository repo
) : ILabResultService
{
    // ==================== MAPPING ====================

    private static LabResultDto Map(LabResult result) => new()
    {
        Id = result.Id,

        ServiceOrderId = result.ServiceOrderId,

        MedicalRecordId = result.ServiceOrder.MedicalRecordId,

        ServiceName = result.ServiceOrder.Service.Name,

        TechnicianUserId = result.TechnicianUserId,

        ResultText = result.ResultText,

        Status = result.Status,

        CreatedAt = DateTime.SpecifyKind(
            result.CreatedAt,
            DateTimeKind.Utc),

        ConfirmedAt = result.ConfirmedAt.HasValue
            ? DateTime.SpecifyKind(
                result.ConfirmedAt.Value,
                DateTimeKind.Utc)
            : null
    };

    private static bool IsRecordEditable(ServiceOrder order)
    {
        return order.MedicalRecord.Status ==
                   MedicalRecordStatus.Draft &&

               order.MedicalRecord.Appointment.Status ==
                   AppointmentStatus.InProgress;
    }

    // ==================== CREATE LAB RESULT ====================

    public async Task<ApiResponse<LabResultDto>> CreateResultAsync(
        int technicianUserId,
        CreateLabResultDto dto,
        CancellationToken ct = default)
    {
        if (dto is null ||
            string.IsNullOrWhiteSpace(dto.ResultText))
        {
            return ApiResponse<LabResultDto>.Fail(
                "Kết quả xét nghiệm không được để trống.",
                400);
        }

        return await repo.InTransactionAsync(async token =>
        {
            if (!await repo.IsActiveTechnicianAsync(
                technicianUserId,
                token))
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Tài khoản Technician không hợp lệ.",
                    403);
            }

            var order = await repo.GetOrderAsync(
                dto.ServiceOrderId,
                token);

            if (order is null)
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Không tìm thấy chỉ định xét nghiệm.",
                    404);
            }

            if (!IsRecordEditable(order))
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Hồ sơ khám đã bị khóa. " +
                    "Không thể tạo kết quả xét nghiệm.",
                    409);
            }

            if (!order.Service.RequiresLabResult)
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Dịch vụ này không yêu cầu kết quả xét nghiệm.",
                    400);
            }

            if (order.Status != ServiceOrderStatus.Ordered)
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Chỉ định không còn ở trạng thái chờ thực hiện.",
                    409);
            }

            if (await repo.GetResultByOrderAsync(
                order.Id,
                token) is not null)
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Chỉ định đã có kết quả xét nghiệm.",
                    409);
            }

            var result = new LabResult
            {
                ServiceOrderId = order.Id,

                ServiceOrder = order,

                TechnicianUserId = technicianUserId,

                ResultText = dto.ResultText.Trim(),

                Status = LabResultStatus.Draft,

                CreatedAt = DateTime.UtcNow
            };

            order.Status = ServiceOrderStatus.InProgress;

            await repo.AddResultAsync(result, token);

            await repo.SaveChangesAsync(token);

            return ApiResponse<LabResultDto>.Ok(
                Map(result),
                "Đã tạo kết quả xét nghiệm bản nháp.");

        }, ct);
    }

    // ==================== UPDATE LAB RESULT ====================

    public async Task<ApiResponse<LabResultDto>> UpdateResultAsync(
        int technicianUserId,
        int resultId,
        UpdateLabResultDto dto,
        CancellationToken ct = default)
    {
        if (dto is null ||
            string.IsNullOrWhiteSpace(dto.ResultText))
        {
            return ApiResponse<LabResultDto>.Fail(
                "Kết quả xét nghiệm không được để trống.",
                400);
        }

        return await repo.InTransactionAsync(async token =>
        {
            if (!await repo.IsActiveTechnicianAsync(
                technicianUserId,
                token))
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Tài khoản Technician không hợp lệ.",
                    403);
            }

            var result = await repo.GetResultAsync(
                resultId,
                token);

            if (result is null)
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Không tìm thấy kết quả xét nghiệm.",
                    404);
            }

            if (result.TechnicianUserId != technicianUserId)
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Bạn không phải kỹ thuật viên phụ trách.",
                    403);
            }

            if (!IsRecordEditable(result.ServiceOrder))
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Hồ sơ khám đã bị khóa. " +
                    "Không thể chỉnh sửa kết quả.",
                    409);
            }

            if (result.Status != LabResultStatus.Draft ||

                result.ServiceOrder.Status !=
                    ServiceOrderStatus.InProgress)
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Kết quả đã xác nhận hoặc không còn " +
                    "ở trạng thái có thể chỉnh sửa.",
                    409);
            }

            result.ResultText = dto.ResultText.Trim();

            await repo.SaveChangesAsync(token);

            return ApiResponse<LabResultDto>.Ok(
                Map(result),
                "Cập nhật kết quả xét nghiệm thành công.");

        }, ct);
    }

    // ==================== CONFIRM LAB RESULT ====================

    public async Task<ApiResponse<LabResultDto>> ConfirmResultAsync(
        int technicianUserId,
        int resultId,
        CancellationToken ct = default)
    {
        return await repo.InTransactionAsync(async token =>
        {
            if (!await repo.IsActiveTechnicianAsync(
                technicianUserId,
                token))
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Tài khoản Technician không hợp lệ.",
                    403);
            }

            var result = await repo.GetResultAsync(
                resultId,
                token);

            if (result is null)
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Không tìm thấy kết quả xét nghiệm.",
                    404);
            }

            if (result.TechnicianUserId != technicianUserId)
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Bạn không phải kỹ thuật viên phụ trách.",
                    403);
            }

            // Không xác nhận hoặc thay đổi hồ sơ đã khóa.

            if (!IsRecordEditable(result.ServiceOrder))
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Hồ sơ khám đã bị khóa. " +
                    "Không thể xác nhận kết quả.",
                    409);
            }

            if (result.Status != LabResultStatus.Draft ||

                result.ServiceOrder.Status !=
                    ServiceOrderStatus.InProgress)
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Kết quả không ở trạng thái có thể xác nhận.",
                    409);
            }

            if (string.IsNullOrWhiteSpace(result.ResultText))
            {
                return ApiResponse<LabResultDto>.Fail(
                    "Chưa có nội dung kết quả xét nghiệm.",
                    400);
            }

            result.Status = LabResultStatus.Confirmed;

            result.ConfirmedAt = DateTime.UtcNow;

            result.ServiceOrder.Status =
                ServiceOrderStatus.Completed;

            await repo.SaveChangesAsync(token);

            return ApiResponse<LabResultDto>.Ok(
                Map(result),
                "Xác nhận kết quả xét nghiệm thành công.");

        }, ct);
    }

    // ==================== GET RESULT BY ORDER ====================

    public async Task<ApiResponse<LabResultDto>>
        GetResultByOrderAsync(
            int actorUserId,
            int orderId,
            CancellationToken ct = default)
    {
        var result = await repo.GetResultByOrderAsync(
            orderId,
            ct);

        if (result is null)
        {
            return ApiResponse<LabResultDto>.Fail(
                "Không tìm thấy kết quả xét nghiệm.",
                404);
        }

        var recordId = result.ServiceOrder.MedicalRecordId;

        var isDoctor = await repo.IsAssignedDoctorAsync(
            actorUserId,
            recordId,
            ct);

        var isTechnician =
            result.TechnicianUserId == actorUserId &&

            await repo.IsActiveTechnicianAsync(
                actorUserId,
                ct);

        if (!isDoctor && !isTechnician)
        {
            return ApiResponse<LabResultDto>.Fail(
                "Không có quyền xem kết quả này.",
                403);
        }

        if (isDoctor && !isTechnician &&

            result.Status != LabResultStatus.Confirmed)
        {
            return ApiResponse<LabResultDto>.Fail(
                "Kết quả xét nghiệm chưa được xác nhận.",
                409);
        }

        return ApiResponse<LabResultDto>.Ok(
            Map(result));
    }

    // ==================== DOCTOR RESULTS ====================

    public async Task<ApiResponse<List<LabResultDto>>>
        GetDoctorResultsAsync(
            int doctorUserId,
            CancellationToken ct = default)
    {
        var results = await repo.GetDoctorResultsAsync(
            doctorUserId,
            ct);

        var data = results

            .Where(r =>
                r.Status == LabResultStatus.Confirmed &&

                r.ServiceOrder.Status ==
                    ServiceOrderStatus.Completed)

            .Select(Map)

            .ToList();

        return ApiResponse<List<LabResultDto>>.Ok(
            data,
            "Lấy danh sách kết quả xét nghiệm thành công.");
    }

    // ==================== PATIENT RESULTS ====================

    public async Task<ApiResponse<List<LabResultDto>>>
        GetPatientResultsAsync(
            int patientUserId,
            CancellationToken ct = default)
    {
        var results = await repo.GetPatientResultsAsync(
            patientUserId,
            ct);

        var data = results

            .Where(r =>
                r.Status == LabResultStatus.Confirmed &&

                r.ServiceOrder.Status ==
                    ServiceOrderStatus.Completed &&

                r.ServiceOrder.MedicalRecord.Status ==
                    MedicalRecordStatus.Completed &&

                r.ServiceOrder.MedicalRecord.Appointment.Status ==
                    AppointmentStatus.Completed)

            .Select(Map)

            .ToList();

        return ApiResponse<List<LabResultDto>>.Ok(
            data,
            "Lấy danh sách kết quả xét nghiệm thành công.");
    }
}