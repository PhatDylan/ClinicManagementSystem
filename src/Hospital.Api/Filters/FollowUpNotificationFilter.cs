using Hospital.Api.Hubs;
using Hospital.Application.Common;
using Hospital.Application.MedicalRecords;
using Hospital.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Api.Filters;

public sealed class FollowUpNotificationFilter(IHubContext<ClinicRealtimeHub> hub, HospitalDbContext db, ILogger<FollowUpNotificationFilter> logger) : IAsyncActionFilter
{
    // =====================================================
    // ACTION EXECUTION
    // =====================================================

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        // Thực hiện nghiệp vụ trước.
        // Service sẽ tự lưu và commit transaction.

        var executed = await next();

        if (executed.Exception is not null ||
            executed.Canceled)
        {
            return;
        }

        var request =
            context.HttpContext.Request;

        // =================================================
        // ONLY CREATE / UPDATE MEDICAL RECORD
        // =================================================

        if (!HttpMethods.IsPost(request.Method) &&
            !HttpMethods.IsPut(request.Method))
        {
            return;
        }

        var controller =
            context.RouteData.Values["controller"]
                ?.ToString();

        if (!string.Equals(
            controller,
            "MedicalRecords",
            StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        // Chỉ xử lý response nghiệp vụ thành công.

        if (executed.Result is not ObjectResult result ||
            result.Value is not ApiResponse<MedicalRecordDto> response)
        {
            return;
        }

        if (!response.Success ||
            response.StatusCode < 200 ||
            response.StatusCode >= 300)
        {
            return;
        }

        // =================================================
        // GET FOLLOW-UP APPOINTMENT
        // =================================================

        var followUpId =
            response.Data?.FollowUpAppointmentId;

        if (followUpId is not > 0)
        {
            return;
        }

        try
        {
            var patientUserId = await db.Appointments

                .AsNoTracking()

                .Where(a =>

                    a.Id == followUpId.Value &&

                    a.PreviousMedicalRecordId != null &&

                    a.Patient.User != null &&

                    a.Patient.User.IsActive &&

                    a.Patient.User.UserRoles.Any(ur =>
                        ur.Role.RoleName == "Patient"))

                .Select(a =>
                    (int?)a.Patient.UserId)

                .FirstOrDefaultAsync();

            if (patientUserId is not > 0)
            {
                // Bệnh nhân có thể chưa liên kết tài khoản.
                // Không phát SignalR đến Patient khác.

                return;
            }

            // =================================================
            // SESSION KEY
            // =================================================

            var rawSessionKey =
                request.Headers["X-Session-Key"]
                    .ToString();

            var sessionKey =
                Guid.TryParse(
                    rawSessionKey,
                    out var guid)

                && guid != Guid.Empty

                    ? guid.ToString("N")

                    : "";

            // =================================================
            // SEND SIGNALR TO PATIENT OWNER
            // =================================================

            // ClinicChangeNotificationFilter hiện tại
            // đã gửi AppointmentsChanged cho Receptionist.
            //
            // Filter mới chỉ bổ sung Patient sở hữu lịch.
            //
            // Không broadcast đến toàn bộ PatientsGroup.
            // Không gửi chẩn đoán, bệnh án hoặc dữ liệu cá nhân
            // trực tiếp qua SignalR.

            await hub.Clients

                .Group(
                    ClinicRealtimeHub.UserGroup(
                        patientUserId.Value))

                .SendAsync(

                    "AppointmentsChanged",

                    sessionKey);

            logger.LogInformation(
                "Follow-up realtime notification sent. " +
                "AppointmentId: {AppointmentId}",
                followUpId.Value);
        }
        catch (Exception ex)
        {
            // Nếu SignalR lỗi sau khi commit thì không
            // được biến request lưu bệnh án thành thất bại.

            logger.LogWarning(
                ex,
                "Không gửi được thông báo tái khám realtime.");
        }
    }
}