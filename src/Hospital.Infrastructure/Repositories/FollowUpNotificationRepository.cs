using System.Data;
using System.Globalization;

using Hospital.Domain.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class FollowUpNotificationRepository(
    HospitalDbContext db)
    : IFollowUpNotificationRepository
{
    // ==================== SETTINGS ====================

    private const int BatchSize = 200;

    private const int MaxEmailAttempts = 3;

    private const int EmailRetryMinutes = 5;

    private static readonly TimeOnly ReminderTime =
        new(8, 0);

    private static readonly TimeSpan VietnamOffset =
        TimeSpan.FromHours(7);

    private static readonly CultureInfo VietnamCulture =
        CultureInfo.GetCultureInfo("vi-VN");

    private const string PendingExpiredReason =
        "Quá ngày đề xuất tái khám nhưng chưa xác nhận lịch.";

    private const string MissedReason =
        "Bệnh nhân không đến check-in vào ngày tái khám.";

    // ==================== DATE TIME ====================

    private static DateTime Utc(DateTime value) =>
        DateTime.SpecifyKind(
            value,
            DateTimeKind.Utc);

    private static DateTime VietnamTime(DateTime utc) =>
        Utc(utc).Add(VietnamOffset);

    private static DateOnly VietnamDate(DateTime utc) =>
        DateOnly.FromDateTime(VietnamTime(utc));

    private static DateTime StartOfDayUtc(DateOnly date) =>
        Utc(date.ToDateTime(TimeOnly.MinValue)
            .Subtract(VietnamOffset));

    private static bool IsReminderTime(DateTime utcNow) =>
        TimeOnly.FromDateTime(
            VietnamTime(utcNow)) >= ReminderTime;

    private static string FormatDate(DateOnly? date) =>
        date?.ToString(
            "dd/MM/yyyy",
            VietnamCulture)
        ?? "Chưa xác định";

    private static string FormatAppointment(
        DateTime utcDate) =>
        VietnamTime(utcDate)
            .ToString(
                "HH:mm dd/MM/yyyy",
                VietnamCulture);

    // ==================== BASE QUERY ====================

    private IQueryable<Appointment> FollowUpQuery()
    {
        return db.Appointments

            .AsNoTracking()

            .Where(a =>

                a.PreviousMedicalRecordId != null &&

                a.PreviousMedicalRecord != null &&

                a.PreviousMedicalRecord.Appointment.PatientId
                    == a.PatientId &&

                a.PreviousMedicalRecord.Appointment.DoctorId
                    == a.DoctorId);
    }

    // ==================== CONFIRMED FOLLOW-UP ====================

    private IQueryable<Appointment> ConfirmedQuery()
    {
        return FollowUpQuery()

            .Where(a =>

                a.Status == AppointmentStatus.Booked &&

                a.FollowUpConfirmedAt != null &&

                a.CheckedInAt == null &&

                a.Doctor.IsActive &&

                a.PreviousMedicalRecord!.Status ==
                    MedicalRecordStatus.Completed &&

                a.PreviousMedicalRecord.Appointment.Status ==
                    AppointmentStatus.Completed);
    }

    // =====================================================
    // GET NOTIFICATIONS
    // =====================================================

    public async Task<List<NotificationReadModel>>
        GetNotificationsAsync(
            int userId,
            NotificationAccess access,
            CancellationToken ct = default)
    {
        var result = new List<NotificationReadModel>();

        var today = VietnamDate(DateTime.UtcNow);

        switch (access.Role)
        {
            case "Receptionist":

                if (access.Has("appointments.read"))
                {
                    await LoadReceptionistAsync(
                        result,
                        today,
                        ct);
                }

                break;

            case "Patient":

                await LoadPatientAsync(
                    userId,
                    result,
                    today,
                    ct);

                break;
        }

        return result;
    }

    // =====================================================
    // RECEPTIONIST - PENDING FOLLOW-UPS
    // =====================================================

    private async Task LoadReceptionistAsync(
        List<NotificationReadModel> result,
        DateOnly today,
        CancellationToken ct)
    {
        var appointments = await FollowUpQuery()

            .Where(a =>

                a.Status ==
                    AppointmentStatus.PendingFollowUp &&

                a.FollowUpProposedDate.HasValue &&

                a.FollowUpProposedDate.Value >= today)

            .Select(a => new
            {
                a.Id,

                a.FollowUpProposedDate,

                a.FollowUpRequestedAt,

                a.IsFreeFollowUp,

                PatientName = a.Patient.FullName,

                DoctorName = a.Doctor.FullName,

                ReadyToConfirm =

                    a.PreviousMedicalRecord!.Status ==
                        MedicalRecordStatus.Completed &&

                    a.PreviousMedicalRecord.Appointment.Status ==
                        AppointmentStatus.Completed
            })

            .OrderBy(x => x.FollowUpProposedDate)

            .ThenByDescending(x => x.FollowUpRequestedAt)

            .ToListAsync(ct);

        foreach (var item in appointments)
        {
            var feeLabel = item.IsFreeFollowUp

                ? "Miễn phí khám lại."

                : "Có phí tái khám.";

            var workflowLabel = item.ReadyToConfirm

                ? "Vui lòng chốt khung giờ với bệnh nhân."

                : "Chờ bác sĩ hoàn thành bệnh án trước khi xác nhận.";

            result.Add(new NotificationReadModel(
                Kind: "receptionist-followup",

                TargetId: item.Id,

                Title: "Lịch tái khám chờ xác nhận",

                Message:
                    $"BS. {item.DoctorName} chỉ định tái khám " +
                    $"cho {item.PatientName} vào ngày " +
                    $"{FormatDate(item.FollowUpProposedDate)}. " +
                    $"{feeLabel} {workflowLabel}",

                TimeUtc: item.FollowUpRequestedAt,

                TimeLabel: "Thời điểm đề xuất",

                AppointmentId: item.Id,

                IsTask: true
            ));
        }
    }

    // =====================================================
    // PATIENT - FOLLOW-UP NOTIFICATIONS
    // =====================================================

    private async Task LoadPatientAsync(
        int userId,
        List<NotificationReadModel> result,
        DateOnly today,
        CancellationToken ct)
    {
        var todayUtc =
            StartOfDayUtc(today);

        var tomorrowUtc =
            StartOfDayUtc(today.AddDays(1));

        var dayAfterTomorrowUtc =
            StartOfDayUtc(today.AddDays(2));

        var sinceDate =
            today.AddDays(-30);

        var sinceUtc =
            StartOfDayUtc(sinceDate);

        var appointments = await FollowUpQuery()

            .Where(a =>

                a.Patient.UserId == userId &&

                a.Patient.User != null &&

                a.Patient.User.IsActive &&

                a.Patient.User.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Patient"))

            .Where(a =>

                (
                    a.Status ==
                        AppointmentStatus.PendingFollowUp &&

                    a.FollowUpProposedDate.HasValue &&

                    a.FollowUpProposedDate.Value >= today
                )

                ||

                (
                    a.Status == AppointmentStatus.Booked &&

                    a.FollowUpConfirmedAt.HasValue &&

                    a.AppointmentDate >= todayUtc
                )

                ||

                (
                    a.Status == AppointmentStatus.Missed &&

                    a.AppointmentDate >= sinceUtc
                )

                ||

                (
                    a.Status == AppointmentStatus.Cancelled &&

                    (
                        (
                            a.FollowUpProposedDate.HasValue &&

                            a.FollowUpProposedDate.Value >= sinceDate
                        )

                        ||

                        a.FollowUpRequestedAt >= sinceUtc

                        ||

                        (
                            a.FollowUpConfirmedAt.HasValue &&

                            a.AppointmentDate >= sinceUtc
                        )
                    )
                ))

            .Select(a => new
            {
                a.Id,

                a.Status,

                a.AppointmentDate,

                a.FollowUpProposedDate,

                a.FollowUpRequestedAt,

                a.FollowUpConfirmedAt,

                a.FollowUpReminderSentAt,

                a.FollowUpReminderReadAt,

                a.FollowUpNotes,

                a.ClinicRoomSnapshot,

                a.CheckedInAt,

                a.IsFreeFollowUp,

                a.CancellationReason,

                DoctorName = a.Doctor.FullName,

                DoctorSpecialty = a.Doctor.Specialty,

                ReadyToConfirm =

                    a.PreviousMedicalRecord!.Status ==
                        MedicalRecordStatus.Completed &&

                    a.PreviousMedicalRecord.Appointment.Status ==
                        AppointmentStatus.Completed
            })

            .OrderByDescending(x => x.FollowUpRequestedAt)

            .ToListAsync(ct);

        foreach (var item in appointments)
        {
            var feeLabel = item.IsFreeFollowUp

                ? "Miễn phí khám lại."

                : "Có phí tái khám.";

            // ==================== PENDING FOLLOW-UP ====================

            if (item.Status ==
                AppointmentStatus.PendingFollowUp)
            {
                var workflowLabel = item.ReadyToConfirm

                    ? "Vui lòng chọn khung giờ và xác nhận lịch."

                    : "Bạn có thể xác nhận sau khi bác sĩ " +
                      "hoàn thành bệnh án hiện tại.";

                result.Add(new NotificationReadModel(
                    Kind: "patient-followup",

                    TargetId: item.Id,

                    Title: "Bạn có lịch tái khám mới",

                    Message:
                        $"BS. {item.DoctorName} đề xuất tái khám " +
                        $"ngày {FormatDate(item.FollowUpProposedDate)}. " +
                        $"{feeLabel} {workflowLabel}",

                    TimeUtc: item.FollowUpRequestedAt,

                    TimeLabel: "Thời điểm chỉ định",

                    AppointmentId: item.Id,

                    IsTask: true
                ));

                continue;
            }

            // ==================== CONFIRMED FOLLOW-UP ====================

            if (item.Status == AppointmentStatus.Booked)
            {
                var hasReminder =

                    item.FollowUpReminderSentAt.HasValue &&

                    item.CheckedInAt == null &&

                    item.AppointmentDate >= todayUtc &&

                    item.AppointmentDate < dayAfterTomorrowUtc;

                if (hasReminder)
                {
                    var isToday =
                        item.AppointmentDate < tomorrowUtc;

                    var appointmentDate =
                        VietnamTime(item.AppointmentDate)
                            .ToString("dd/MM/yyyy");

                    var room = string.IsNullOrWhiteSpace(
                        item.ClinicRoomSnapshot)

                        ? "Liên hệ quầy lễ tân để biết phòng khám."

                        : item.ClinicRoomSnapshot;

                    var message =

                        $"Lịch tái khám lúc " +

                        $"{VietnamTime(item.AppointmentDate):HH:mm} " +

                        $"với BS. {item.DoctorName} " +

                        $"({item.DoctorSpecialty}).\n" +

                        $"Phòng khám: {room}\n";

                    if (!string.IsNullOrWhiteSpace(
                            item.FollowUpNotes))
                    {
                        message +=

                            $"Lời dặn của bác sĩ: " +

                            $"{item.FollowUpNotes.Trim()}\n";
                    }

                    message +=
                        "Vui lòng đến quầy lễ tân " +
                        "trước giờ khám để làm thủ tục.";

                    result.Add(new NotificationReadModel(
                        Kind: "patient-followup-reminder",

                        TargetId: item.Id,

                        Title: isToday

                            ? $"Nhắc lịch tái khám hôm nay ({appointmentDate})"

                            : $"Nhắc lịch tái khám ngày mai ({appointmentDate})",

                        Message: message,

                        TimeUtc: item.FollowUpReminderSentAt,

                        TimeLabel: "Thời điểm nhắc lịch",

                        AppointmentId: item.Id,

                        // Chưa đọc: nằm trong tab Chờ xử lý
                        // và được tính vào badge.
                        //
                        // Đã đọc: chuyển sang tab Thông tin.

                        IsTask:
                            !item.FollowUpReminderReadAt.HasValue
                    ));
                }
                else
                {
                    result.Add(new NotificationReadModel(
                        Kind: "patient-followup-confirmed",

                        TargetId: item.Id,

                        Title: "Lịch tái khám đã được xác nhận",

                        Message:
                            $"Bạn có lịch tái khám với " +
                            $"BS. {item.DoctorName} vào " +
                            $"{FormatAppointment(item.AppointmentDate)}. " +
                            feeLabel,

                        TimeUtc: item.FollowUpConfirmedAt,

                        TimeLabel: "Thời điểm xác nhận",

                        AppointmentId: item.Id,

                        IsTask: false
                    ));
                }

                continue;
            }

            // ==================== MISSED ====================

            if (item.Status == AppointmentStatus.Missed)
            {
                result.Add(new NotificationReadModel(
                    Kind: "patient-followup-missed",

                    TargetId: item.Id,

                    Title: "Bạn đã bỏ lỡ lịch tái khám",

                    Message:
                        $"Lịch tái khám ngày " +
                        $"{FormatAppointment(item.AppointmentDate)} " +
                        "đã quá hạn và chưa được Check-in. " +
                        "Vui lòng liên hệ phòng khám nếu cần đặt lại lịch.",

                    TimeUtc: item.AppointmentDate,

                    TimeLabel: "Giờ hẹn đã bỏ lỡ",

                    AppointmentId: item.Id,

                    IsTask: false
                ));

                continue;
            }

            // ==================== CANCELLED ====================

            if (item.Status == AppointmentStatus.Cancelled)
            {
                var reason =
                    string.IsNullOrWhiteSpace(
                        item.CancellationReason)

                    ? "Lịch không còn hiệu lực."

                    : item.CancellationReason;

                result.Add(new NotificationReadModel(
                    Kind: "patient-followup-cancelled",

                    TargetId: item.Id,

                    Title: "Lịch tái khám đã bị hủy",

                    Message:
                        $"Lịch tái khám #{item.Id} với " +
                        $"BS. {item.DoctorName} không còn hiệu lực. " +
                        reason,

                    TimeUtc: item.FollowUpConfirmedAt.HasValue

                        ? item.AppointmentDate

                        : item.FollowUpRequestedAt,

                    TimeLabel: item.FollowUpConfirmedAt.HasValue

                        ? "Giờ hẹn trước khi hủy"

                        : "Thời điểm đề xuất ban đầu",

                    AppointmentId: item.Id,

                    IsTask: false
                ));
            }
        }

        // ==================== ZERO AMOUNT INVOICES ====================

        var zeroInvoices = await db.Invoices

            .AsNoTracking()

            .Where(i =>

                i.Appointment.Patient.UserId == userId &&

                i.Appointment.Patient.User != null &&

                i.Appointment.Patient.User.IsActive &&

                i.Appointment.Patient.User.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Patient") &&

                i.Status == InvoiceStatus.Paid &&

                i.TotalAmount == 0m &&

                !i.Payments.Any() &&

                i.CreatedAt >= sinceUtc)

            .Select(i => new
            {
                i.Id,

                i.AppointmentId,

                i.CreatedAt
            })

            .OrderByDescending(i => i.CreatedAt)

            .Take(30)

            .ToListAsync(ct);

        foreach (var item in zeroInvoices)
        {
            result.Add(new NotificationReadModel(
                Kind: "patient-paid",

                TargetId: item.Id,

                Title: "Hóa đơn không phát sinh khoản thu",

                Message:
                    $"Hóa đơn #{item.Id} đã hoàn tất. " +
                    "Bạn không cần thực hiện thanh toán.",

                TimeUtc: item.CreatedAt,

                TimeLabel: "Ngày lập hóa đơn",

                AppointmentId: item.AppointmentId,

                IsTask: false
            ));
        }
    }

    // =====================================================
    // AUTOMATIC FOLLOW-UP MAINTENANCE
    // =====================================================

    public async Task<FollowUpMaintenanceResult>
        ProcessDueAsync(
            DateTime utcNow,
            CancellationToken ct = default)
    {
        utcNow = Utc(utcNow);

        var today = VietnamDate(utcNow);

        var todayUtc =
            StartOfDayUtc(today);

        var tomorrowUtc =
            StartOfDayUtc(today.AddDays(1));

        var dayAfterTomorrowUtc =
            StartOfDayUtc(today.AddDays(2));

        var patientUserIds = new HashSet<int>();

        var doctorUserIds = new HashSet<int>();

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                ct);

        try
        {
            // ==================== EXPIRED FOLLOW-UPS ====================

            var expiredAppointments = await db.Appointments

                .AsTracking()

                .Where(a =>

                    a.PreviousMedicalRecordId != null &&

                    (
                        (
                            a.Status ==
                                AppointmentStatus.PendingFollowUp &&

                            a.FollowUpProposedDate.HasValue &&

                            a.FollowUpProposedDate.Value < today
                        )

                        ||

                        (
                            a.Status == AppointmentStatus.Booked &&

                            a.AppointmentDate < todayUtc &&

                            a.CheckedInAt == null
                        )
                    ))

                .OrderBy(a => a.AppointmentDate)

                .ThenBy(a => a.Id)

                .Take(BatchSize)

                .Select(a => new
                {
                    Appointment = a,

                    PatientUserId = a.Patient.UserId,

                    DoctorUserId = a.Doctor.UserId
                })

                .ToListAsync(ct);

            foreach (var item in expiredAppointments)
            {
                var appointment = item.Appointment;

                if (appointment.Status ==
                    AppointmentStatus.PendingFollowUp)
                {
                    appointment.Status =
                        AppointmentStatus.Cancelled;

                    appointment.CancellationReason =
                        PendingExpiredReason;
                }
                else
                {
                    appointment.Status =
                        AppointmentStatus.Missed;

                    appointment.CancellationReason =
                        MissedReason;
                }

                AddUserId(
                    patientUserIds,
                    item.PatientUserId);

                AddUserId(
                    doctorUserIds,
                    item.DoctorUserId);
            }

            // ==================== REMINDERS ====================

            var reminderCount = 0;

            // Chỉ tạo nhắc lịch từ 08:00 sáng.
            // Nghiệp vụ xử lý lịch quá hạn vẫn chạy
            // bình thường trước 08:00.

            if (IsReminderTime(utcNow))
            {
                var reminderAppointments =

                    await ConfirmedQuery()

                        .AsTracking()

                        .Where(a =>

                            a.FollowUpReminderSentAt == null &&

                            a.AppointmentDate >= tomorrowUtc &&

                            a.AppointmentDate < dayAfterTomorrowUtc)

                        .OrderBy(a => a.AppointmentDate)

                        .ThenBy(a => a.Id)

                        .Take(BatchSize)

                        .Select(a => new
                        {
                            Appointment = a,

                            PatientUserId = a.Patient.UserId
                        })

                        .ToListAsync(ct);

                foreach (var item in reminderAppointments)
                {
                    var appointment = item.Appointment;

                    appointment.FollowUpReminderSentAt =
                        utcNow;

                    // Khởi tạo đợt nhắc lịch mới.
                    // Bao gồm trường hợp vừa đổi lịch.

                    appointment.FollowUpReminderReadAt =
                        null;

                    appointment.FollowUpReminderEmailSentAt =
                        null;

                    appointment.FollowUpReminderEmailAttempts =
                        0;

                    appointment.FollowUpReminderEmailLastAttemptAt =
                        null;

                    AddUserId(
                        patientUserIds,
                        item.PatientUserId);
                }

                reminderCount =
                    reminderAppointments.Count;
            }

            if (expiredAppointments.Count > 0 ||
                reminderCount > 0)
            {
                await db.SaveChangesAsync(ct);
            }

            await transaction.CommitAsync(ct);

            return new FollowUpMaintenanceResult(
                ExpiredCount: expiredAppointments.Count,

                ReminderCount: reminderCount,

                PatientUserIds: patientUserIds.ToArray(),

                DoctorUserIds: doctorUserIds.ToArray()
            );
        }
        catch
        {
            await transaction.RollbackAsync(
                CancellationToken.None);

            throw;
        }
    }

    // =====================================================
    // CLAIM EMAIL TO SEND
    // =====================================================

    public async Task<FollowUpReminderEmail?>
        ClaimNextEmailAsync(
            DateTime utcNow,
            CancellationToken ct = default)
    {
        utcNow = Utc(utcNow);

        if (!IsReminderTime(utcNow))
            return null;

        var today =
            VietnamDate(utcNow);

        var tomorrowUtc =
            StartOfDayUtc(today.AddDays(1));

        var dayAfterTomorrowUtc =
            StartOfDayUtc(today.AddDays(2));

        var retryBefore =
            utcNow.AddMinutes(-EmailRetryMinutes);

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                ct);

        var item = await ConfirmedQuery()

            .AsTracking()

            .Where(a =>

                a.AppointmentDate >= tomorrowUtc &&

                a.AppointmentDate < dayAfterTomorrowUtc &&

                a.FollowUpReminderSentAt != null &&

                a.FollowUpReminderEmailSentAt == null &&

                a.FollowUpReminderEmailAttempts <
                    MaxEmailAttempts &&

                (
                    a.FollowUpReminderEmailLastAttemptAt == null ||

                    a.FollowUpReminderEmailLastAttemptAt <=
                        retryBefore
                ) &&

                // Tài khoản Patient còn hoạt động.

                a.Patient.UserId != null &&

                a.Patient.User != null &&

                a.Patient.User.IsActive &&

                a.Patient.User.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Patient") &&

                // Chỉ sử dụng Email liên hệ trùng với
                // Email đã được xác minh.
                //
                // Không sử dụng Email liên hệ mới
                // chưa được xác minh.

                a.Patient.EmailVerifiedAtUtc != null &&

                a.Patient.Email != null &&

                a.Patient.RecoveryEmail != null &&

                a.Patient.RecoveryEmail != "" &&

                a.Patient.Email == a.Patient.RecoveryEmail)

            .OrderBy(a => a.FollowUpReminderEmailAttempts)

            .ThenBy(a => a.AppointmentDate)

            .ThenBy(a => a.Id)

            .Select(a => new
            {
                Appointment = a,

                Email = a.Patient.RecoveryEmail!,

                DoctorName = a.Doctor.FullName
            })

            .FirstOrDefaultAsync(ct);

        if (item is null)
        {
            await transaction.CommitAsync(ct);

            return null;
        }

        var appointment = item.Appointment;

        appointment.FollowUpReminderEmailAttempts++;

        appointment.FollowUpReminderEmailLastAttemptAt =
            utcNow;

        var reminder = new FollowUpReminderEmail(
            AppointmentId: appointment.Id,

            RecipientEmail: item.Email,

            DoctorName: item.DoctorName,

            ClinicRoom: appointment.ClinicRoomSnapshot,

            AppointmentDateUtc:
                Utc(appointment.AppointmentDate),

            ReminderAtUtc:
                Utc(appointment.FollowUpReminderSentAt!.Value),

            AttemptAtUtc: utcNow,

            AttemptNumber:
                appointment.FollowUpReminderEmailAttempts
        );

        await db.SaveChangesAsync(ct);

        // Commit trước khi kết nối SMTP.
        // Không giữ transaction trong lúc gửi Email.

        await transaction.CommitAsync(ct);

        return reminder;
    }

    // =====================================================
    // EMAIL SENT SUCCESSFULLY
    // =====================================================

    public async Task<bool> CompleteEmailAsync(
        FollowUpReminderEmail reminder,
        DateTime utcNow,
        CancellationToken ct = default)
    {
        utcNow = Utc(utcNow);

        var updated = await db.Appointments

            .Where(a =>

                a.Id == reminder.AppointmentId &&

                a.FollowUpReminderSentAt ==
                    reminder.ReminderAtUtc &&

                a.AppointmentDate ==
                    reminder.AppointmentDateUtc &&

                a.FollowUpReminderEmailLastAttemptAt ==
                    reminder.AttemptAtUtc &&

                a.FollowUpReminderEmailSentAt == null)

            .ExecuteUpdateAsync(
                setters => setters

                    .SetProperty(
                        a => a.FollowUpReminderEmailSentAt,

                        (DateTime?)utcNow),

                ct);

        return updated > 0;
    }

    // =====================================================
    // PATIENT - MARK REMINDER AS READ
    // =====================================================

    public async Task<bool> MarkReminderReadAsync(
        int userId,
        int appointmentId,
        DateTime reminderAtUtc,
        DateTime utcNow,
        CancellationToken ct = default)
    {
        reminderAtUtc = Utc(reminderAtUtc);

        utcNow = Utc(utcNow);

        if (userId <= 0 || appointmentId <= 0)
            return false;

        var updated = await FollowUpQuery()

            .Where(a =>

                a.Id == appointmentId &&

                a.Patient.UserId == userId &&

                a.Patient.User != null &&

                a.Patient.User.IsActive &&

                a.Patient.User.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Patient") &&

                a.Status == AppointmentStatus.Booked &&

                a.CheckedInAt == null &&

                a.FollowUpReminderSentAt ==
                    reminderAtUtc)

            .ExecuteUpdateAsync(
                setters => setters

                    .SetProperty(
                        a => a.FollowUpReminderReadAt,

                        a => a.FollowUpReminderReadAt
                            ?? utcNow),

                ct);

        return updated > 0;
    }

    // ==================== USER ID HELPER ====================

    private static void AddUserId(
        HashSet<int> target,
        int? userId)
    {
        if (userId is > 0)
        {
            target.Add(userId.Value);
        }
    }
}