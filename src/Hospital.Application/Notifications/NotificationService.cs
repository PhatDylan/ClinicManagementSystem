using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hospital.Application.Common;
using Hospital.Domain.Common;
using Hospital.Domain.Interfaces;

namespace Hospital.Application.Notifications;

public sealed class NotificationService(
    INotificationRepository repo,
    IFollowUpNotificationRepository followUpRepo
) : INotificationService
{
    // =====================================================
    // GET MY NOTIFICATIONS
    // =====================================================

    public async Task<ApiResponse<NotificationInboxDto>>
        GetMineAsync(
            int userId,
            IReadOnlyCollection<string> tokenRoles,
            CancellationToken ct = default)
    {
        if (userId <= 0)
        {
            return ApiResponse<NotificationInboxDto>.Fail(
                "Tài khoản không hợp lệ.",
                401);
        }

        // ==================== ACCESS ====================

        var accessList =
            await repo.GetAccessAsync(
                userId,
                ct);

        var validAccess = accessList

            .Where(x => tokenRoles.Contains(

                x.Role,

                StringComparer.OrdinalIgnoreCase))

            .ToList();

        if (validAccess.Count == 0)
        {
            return ApiResponse<NotificationInboxDto>.Fail(
                "Tài khoản không còn quyền truy cập thông báo.",
                403);
        }

        var notifications =
            new List<NotificationReadModel>();

        // ==================== LOAD ALL NOTIFICATIONS ====================

        foreach (var access in validAccess)
        {
            // Giữ nguyên toàn bộ thông báo cũ.

            var items =
                await repo.GetNotificationsAsync(
                    userId,
                    access,
                    ct);

            notifications.AddRange(items);

            // Bổ sung thông báo tái khám.
            // Chỉ áp dụng cho Receptionist và Patient.

            if (access.Role is "Receptionist" or "Patient")
            {
                var followUps =
                    await followUpRepo.GetNotificationsAsync(
                        userId,
                        access,
                        ct);

                notifications.AddRange(followUps);
            }
        }

        var currentNotifications = notifications
            .DistinctBy(item => $"{item.Kind}:{item.TargetId}")
            .ToList();

        var persistedNotifications = currentNotifications
            .Where(item =>
                !IsScheduleNotification(item.Kind) &&
                !IsFollowUpReminder(item.Kind))
            .Select(item => new NotificationSnapshot(
                SnapshotKey(item),
                item))
            .ToList();

        var persisted = await repo.SyncNotificationSnapshotsAsync(
            userId,
            persistedNotifications,
            ct);

        var persistedByKey = persisted.ToDictionary(
            item => item.SnapshotKey);

        var mappedCurrent = currentNotifications
            .Select(item =>
            {
                if (IsScheduleNotification(item.Kind))
                    return Map(item);

                if (IsFollowUpReminder(item.Kind))
                {
                    return Map(item with
                    {
                        IsRead = !item.IsTask
                    });
                }

                var saved =
                    persistedByKey[SnapshotKey(item)];

                return Map(item with
                {
                    NotificationId = saved.Id,
                    IsRead = saved.IsRead,
                    TimeUtc = item.TimeUtc ??
                              saved.CreatedAtUtc
                });
            })
            .ToList();

        var activeTaskNotificationIds = mappedCurrent
            .Where(item =>
                item.IsTask &&
                !IsFollowUpReminder(item.Kind))
            .Select(item => item.NotificationId)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToHashSet();

        var history = await repo.GetNotificationHistoryAsync(
            userId,
            100,
            ct);

        var historicalInformation = history
            .Where(item =>
                !activeTaskNotificationIds.Contains(item.Id))
            .Select(item => Map(new NotificationReadModel(
                Kind: item.Kind,
                TargetId: item.TargetId,
                Title: item.Title,
                Message: item.Message,
                TimeUtc: item.TimeUtc ?? item.CreatedAtUtc,
                TimeLabel: item.TimeLabel,
                AppointmentId: item.AppointmentId,
                IsTask: false,
                IsRead: item.IsRead,
                NotificationId: item.Id)))
            .ToList();

        var pending = mappedCurrent
            .Where(item => item.IsTask)
            .OrderByDescending(item => Priority(item.Kind))
            .ThenByDescending(item => item.TimeUtc)
            .ThenByDescending(item => item.TargetId)
            .ToList();

        var information = mappedCurrent
            .Where(item => !item.IsTask)
            .Concat(historicalInformation)
            .DistinctBy(item => item.Id)
            .OrderByDescending(item => item.TimeUtc)
            .ThenByDescending(item => item.TargetId)
            .Take(30)
            .ToList();

        var visibleNotifications = pending
            .Concat(information)
            .ToList();

        var unreadScheduleCount = validAccess.Any(access =>
            access.Role.Equals(
                "Doctor",
                StringComparison.OrdinalIgnoreCase))
            ? await repo.GetUnreadDoctorScheduleNotificationCountAsync(
                userId,
                ct)
            : 0;

        var unreadGenericCount =
            await repo.GetUnreadNotificationCountAsync(
                userId,
                ct);

        var unreadPersistentCount =
            unreadGenericCount + unreadScheduleCount;

        // ==================== BUILD INBOX ====================

        var result = new NotificationInboxDto
        {
            UnreadScheduleCount = unreadScheduleCount,
            UnreadPersistentCount = unreadPersistentCount,
            UnreadNotificationCount = visibleNotifications.Count(
                item => !item.IsRead),

            // Công việc chưa hoàn thành.

            Pending = pending,

            // Thông báo cập nhật thông tin.
            // Giữ lịch sử riêng với các việc đang chờ xử lý.

            Information = information
        };

        return ApiResponse<NotificationInboxDto>.Ok(
            result,
            "Lấy thông báo thành công.");
    }

    private static bool IsScheduleNotification(string kind) =>
        kind == "doctor-schedule-change";

    private static bool IsFollowUpReminder(string kind) =>
        kind == "patient-followup-reminder";

    public async Task<ApiResponse<bool>>
        SubmitDoctorScheduleAbsenceAsync(
            int doctorUserId,
            int scheduleId,
            DateOnly requestedDate,
            string reason,
            CancellationToken ct = default)
    {
        if (doctorUserId <= 0 ||
            scheduleId <= 0 ||
            requestedDate == default ||
            string.IsNullOrWhiteSpace(reason) ||
            reason.Trim().Length > 500)
        {
            return ApiResponse<bool>.Fail(
                "Thông tin báo bận không hợp lệ.",
                400);
        }

        var today = DateOnly.FromDateTime(
            DateTimeOffset.UtcNow
                .ToOffset(TimeSpan.FromHours(7))
                .DateTime);

        if (requestedDate < today)
        {
            return ApiResponse<bool>.Fail(
                "Ngày báo bận không thể ở trong quá khứ.",
                400);
        }

        var result =
            await repo.AddDoctorScheduleAbsenceNotificationsAsync(
                doctorUserId,
                scheduleId,
                requestedDate,
                reason.Trim(),
                ct);

        if (result is null)
        {
            return ApiResponse<bool>.Fail(
                "Ca làm việc không tồn tại hoặc đã ngừng hoạt động.",
                404);
        }

        if (!result.DateMatchesSchedule)
        {
            return ApiResponse<bool>.Fail(
                "Ngày chọn không trùng với thứ của ca làm việc.",
                400);
        }

        if (result.RecipientCount == 0)
        {
            return ApiResponse<bool>.Fail(
                "Hiện không có Admin hoặc Lễ tân đang hoạt động để nhận thông báo.",
                409);
        }

        return ApiResponse<bool>.Ok(
            true,
            "Đã gửi thông báo báo bận đến Admin và Lễ tân.");
    }

    private static string SnapshotKey(NotificationReadModel item)
    {
        var content = JsonSerializer.Serialize(new
        {
            item.Kind,
            item.TargetId,
            item.Title,
            item.Message,
            item.TimeUtc,
            item.TimeLabel,
            item.AppointmentId
        });

        return Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(content)));
    }

    public async Task<ApiResponse<bool>> MarkDoctorScheduleReadAsync(
        int userId,
        int notificationId,
        CancellationToken ct = default)
    {
        if (userId <= 0 || notificationId <= 0)
        {
            return ApiResponse<bool>.Fail(
                "Thông tin thông báo không hợp lệ.",
                400);
        }

        var updated =
            await repo.MarkDoctorScheduleNotificationReadAsync(
                userId,
                notificationId,
                DateTime.UtcNow,
                ct);

        if (!updated)
        {
            return ApiResponse<bool>.Fail(
                "Thông báo không tồn tại.",
                404);
        }

        return ApiResponse<bool>.Ok(
            true,
            "Đã đánh dấu thông báo đã đọc.");
    }

    public async Task<ApiResponse<int>> MarkAllDoctorSchedulesReadAsync(
        int userId,
        CancellationToken ct = default)
    {
        if (userId <= 0)
        {
            return ApiResponse<int>.Fail(
                "Tài khoản không hợp lệ.",
                401);
        }

        var updated =
            await repo.MarkAllDoctorScheduleNotificationsReadAsync(
                userId,
                DateTime.UtcNow,
                ct);

        return ApiResponse<int>.Ok(
            updated,
            "Đã đánh dấu các thông báo lịch trực là đã đọc.");
    }

    public async Task<ApiResponse<bool>> MarkNotificationReadAsync(
        int userId,
        int notificationId,
        CancellationToken ct = default)
    {
        if (userId <= 0 || notificationId <= 0)
        {
            return ApiResponse<bool>.Fail(
                "Thông tin thông báo không hợp lệ.",
                400);
        }

        var updated = await repo.MarkNotificationReadAsync(
            userId,
            notificationId,
            DateTime.UtcNow,
            ct);

        return updated
            ? ApiResponse<bool>.Ok(
                true,
                "Đã đánh dấu thông báo đã đọc.")
            : ApiResponse<bool>.Fail(
                "Thông báo không tồn tại.",
                404);
    }

    public async Task<ApiResponse<int>> MarkAllNotificationsReadAsync(
        int userId,
        CancellationToken ct = default)
    {
        if (userId <= 0)
        {
            return ApiResponse<int>.Fail(
                "Tài khoản không hợp lệ.",
                401);
        }

        var readAtUtc = DateTime.UtcNow;
        var genericCount =
            await repo.MarkAllNotificationsReadAsync(
                userId,
                readAtUtc,
                ct);
        var scheduleCount =
            await repo.MarkAllDoctorScheduleNotificationsReadAsync(
                userId,
                readAtUtc,
                ct);

        return ApiResponse<int>.Ok(
            genericCount + scheduleCount,
            "Đã đánh dấu thông báo là đã đọc.");
    }

    // =====================================================
    // MAP
    // =====================================================

    private static NotificationDto Map(
        NotificationReadModel item)
    {
        return new NotificationDto
        {
            Id = item.NotificationId.HasValue
                ? $"{item.Kind}:{item.NotificationId.Value}"
                : $"{item.Kind}:{item.TargetId}",

            NotificationId = item.NotificationId,

            Kind = item.Kind,

            TargetId = item.TargetId,

            Title = item.Title,

            Message = item.Message,

            Url = BuildUrl(item),

            TimeUtc = item.TimeUtc.HasValue

                ? DateTime.SpecifyKind(
                    item.TimeUtc.Value,
                    DateTimeKind.Utc)

                : null,

            TimeLabel = item.TimeLabel,

            IsTask = item.IsTask,

            IsRead = item.IsRead
        };
    }

    // =====================================================
    // NAVIGATION
    // =====================================================

    private static string BuildUrl(
        NotificationReadModel item)
    {
        return item.Kind switch
        {
            // =================================================
            // ADMIN
            // =================================================

            "admin-stock" =>

                $"/admin/medication-stock" +
                $"?medicationId={item.TargetId}",

            "admin-doctor-account" =>

                $"/admin/users" +
                $"?doctorId={item.TargetId}",

            "admin-doctor-schedule-absence" =>

                $"/admin/doctor-schedules?scheduleId={item.TargetId}",

            // =================================================
            // RECEPTIONIST
            // =================================================

            "receptionist-checkin" or
            "appointment-booked-by-patient" or
            "appointment-rescheduled-by-patient" or
            "appointment-cancelled-by-patient" =>

                $"/receptionist/appointments" +
                $"?appointmentId={item.TargetId}",

            "receptionist-create-invoice" =>

                $"/receptionist/invoices" +
                $"?appointmentId={item.TargetId}",

            "receptionist-payment" =>

                $"/receptionist/payments" +
                $"?invoiceId={item.TargetId}",

            "receptionist-doctor-schedule-absence" =>

                BuildReceptionistAbsenceUrl(item),

            // ==================== FOLLOW-UP ====================

            "receptionist-followup" =>

                $"/receptionist/appointments" +
                $"?appointmentId={item.TargetId}&tab=follow-up",

            // =================================================
            // DOCTOR
            // =================================================

            "doctor-waiting" =>

                $"/doctor/appointments" +
                $"?appointmentId={item.TargetId}",

            "doctor-medical-record" =>

                $"/doctor/appointments" +
                $"?appointmentId={item.AppointmentId}",

            "doctor-lab-result" =>

                $"/doctor/lab-results" +
                $"?medicalRecordId={item.TargetId}" +
                $"&appointmentId={item.AppointmentId}",

            "doctor-prescription" =>

                $"/doctor/prescriptions" +
                $"?medicalRecordId={item.TargetId}" +
                $"&appointmentId={item.AppointmentId}",

            "doctor-schedule" or
            "doctor-schedule-change" =>

                "/staff/profile",

            "doctor-schedule-dispatch" =>

                item.Title.Contains("báo bận", StringComparison.OrdinalIgnoreCase)
                    ? "/staff/profile"
                    : "/doctor/appointments",


            // =================================================
            // TECHNICIAN
            // =================================================

            "technician-lab-order" =>

                $"/technician/lab-results" +
                $"?serviceOrderId={item.TargetId}",

            // =================================================
            // PHARMACIST
            // =================================================

            "pharmacist-dispense" =>

                $"/pharmacist/dispensations" +
                $"?prescriptionId={item.TargetId}",

            // =================================================
            // PATIENT
            // =================================================

            "patient-payment" or
            "patient-paid" =>

                $"/patient/invoices" +
                $"?invoiceId={item.TargetId}",

            "patient-medical-record" =>

                $"/patient/medical-records" +
                $"?medicalRecordId={item.TargetId}",

            "patient-lab-result" =>

                $"/patient/lab-results" +
                $"?labResultId={item.TargetId}",

            "patient-dispensed" =>

                $"/patient/prescriptions" +
                $"?prescriptionId={item.TargetId}",

            // ==================== FOLLOW-UP ====================

            "patient-followup" or
            "patient-followup-confirmed" or
            "patient-followup-reminder" or
            "patient-followup-missed" or
            "patient-followup-cancelled" =>

                $"/patient/appointments" +
                $"?appointmentId={item.TargetId}&tab=follow-up",

            "patient-appointment-doctor-change" or
            "appointment-rescheduled" or
            "appointment-cancelled-by-receptionist" =>

                $"/patient/appointments" +
                $"?appointmentId={item.TargetId}",

            _ => ""

        };
    }

    private static string BuildReceptionistAbsenceUrl(
        NotificationReadModel item)
    {
        var openingParenthesis = item.Message.IndexOf('(');
        var comma = openingParenthesis >= 0
            ? item.Message.IndexOf(',', openingParenthesis + 1)
            : -1;

        if (openingParenthesis < 0 ||
            comma <= openingParenthesis ||
            !DateOnly.TryParseExact(
                item.Message[
                    (openingParenthesis + 1)..comma].Trim(),
                "dd/MM/yyyy",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            return "/receptionist/appointments";
        }

        return
            $"/receptionist/appointments" +
            $"?absenceScheduleId={item.TargetId}" +
            $"&absenceDate={date:yyyy-MM-dd}";
    }

    // =====================================================
    // PRIORITY
    // =====================================================

    private static int Priority(string kind)
    {
        return kind switch
        {
            "doctor-waiting" => 100,

            "technician-lab-order" => 95,

            "patient-followup-reminder" => 95,

            "pharmacist-dispense" => 90,

            "receptionist-checkin" => 85,

            "receptionist-followup" => 84,

            "patient-followup" => 83,

            "doctor-lab-result" => 80,

            "doctor-prescription" => 75,

            "doctor-medical-record" => 70,

            "receptionist-create-invoice" => 65,

            "receptionist-payment" => 60,

            "patient-payment" => 60,

            "admin-stock" => 50,

            "admin-doctor-account" => 40,

            _ => 0
        };
    }
}