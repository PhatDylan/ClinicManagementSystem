using Hospital.Domain.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class NotificationRepository(HospitalDbContext db, IBillingRepository billing) : INotificationRepository
{
    // =====================================================
    // ACTIVE USER / ROLE / PERMISSION
    // =====================================================

    public async Task<List<NotificationAccess>> GetAccessAsync(int userId, CancellationToken ct = default)
    {
        var user = await db.Users
            .AsNoTracking()
            .Include(u => u.Doctor)
            .Include(u => u.Patient)
            .Include(u => u.StaffProfile)
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .ThenInclude(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .AsSplitQuery()
            .FirstOrDefaultAsync(
                u => u.Id == userId && u.IsActive,
                ct);

        if (user is null)
            return [];

        var result = new List<NotificationAccess>();

        foreach (var userRole in user.UserRoles)
        {
            var role = userRole.Role.RoleName;

            var valid = role switch
            {
                "Admin" => true,

                "Doctor" =>
                    user.Doctor is not null &&
                    user.Doctor.IsActive,

                "Patient" =>
                    user.Patient is not null,

                "Receptionist" or
                "Technician" or
                "Pharmacist" =>
                    user.StaffProfile is not null &&
                    user.StaffProfile.IsActive,

                _ => false
            };

            if (!valid)
                continue;

            var permissions = userRole.Role.RolePermissions
                .Select(x => x.Permission.PermissionName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            result.Add(new NotificationAccess(
                role,
                permissions));
        }

        return result;
    }

    // =====================================================
    // DISPATCH BY ROLE
    // =====================================================

    public async Task<List<NotificationReadModel>> GetNotificationsAsync(int userId, NotificationAccess access, CancellationToken ct = default)
    {
        var result = new List<NotificationReadModel>();

        switch (access.Role)
        {
            case "Admin":
                await LoadAdminAsync(result, access, ct);
                break;

            case "Receptionist":
                await LoadReceptionistAsync(result, access, ct);
                break;

            case "Doctor":
                await LoadDoctorAsync(userId, result, access, ct);
                break;

            case "Technician":
                await LoadTechnicianAsync(userId, result, access, ct);
                break;

            case "Pharmacist":
                await LoadPharmacistAsync(result, access, ct);
                break;

            case "Patient":
                await LoadPatientAsync(userId, result, ct);
                break;
        }

        return result;
    }

    public async Task AddDoctorScheduleNotificationAsync(
        DoctorScheduleNotification notification,
        CancellationToken ct = default)
    {
        await db.DoctorScheduleNotifications.AddAsync(
            notification,
            ct);
    }

    public async Task<DoctorScheduleAbsenceSubmissionResult?>
    AddDoctorScheduleAbsenceNotificationsAsync(
        int doctorUserId,
        int scheduleId,
        DateOnly requestedDate,
        string reason,
        CancellationToken ct = default)
    {
        var schedule = await db.DoctorSchedules
            .AsNoTracking()
            .Include(item => item.Doctor)
            .Include(item => item.ConsultationRoom)
            .FirstOrDefaultAsync(
                item =>
                    item.Id == scheduleId &&
                    item.IsActive,
                ct);

        if (schedule is null)
            return null;

        var activeOverride = await db.DoctorScheduleOverrides
            .AsNoTracking()
            .Include(o => o.Doctor)
            .Include(o => o.ConsultationRoom)
            .FirstOrDefaultAsync(o =>
                o.DoctorScheduleId == scheduleId &&
                o.Date == requestedDate &&
                o.StartTime < o.EndTime,
                ct);

        Doctor? reportingDoctor = null;

        if (activeOverride is not null)
        {
            if (activeOverride.Doctor.UserId == doctorUserId &&
                activeOverride.Doctor.IsActive)
            {
                reportingDoctor = activeOverride.Doctor;
            }
        }
        else if (schedule.Doctor.UserId == doctorUserId &&
                 schedule.Doctor.IsActive)
        {
            reportingDoctor = schedule.Doctor;
        }

        if (reportingDoctor is null)
            return null;

        var effectiveStartTime = activeOverride?.StartTime ?? schedule.StartTime;
        var effectiveEndTime = activeOverride?.EndTime ?? schedule.EndTime;
        var effectiveRoom = activeOverride?.ConsultationRoom ?? schedule.ConsultationRoom;

        if (schedule.DayOfWeek != requestedDate.DayOfWeek)
        {
            return new DoctorScheduleAbsenceSubmissionResult(
                DateMatchesSchedule: false,
                RecipientCount: 0);
        }

        var recipients = await db.Users
            .AsNoTracking()
            .Where(user =>
                user.IsActive &&
                (user.UserRoles.Any(item =>
                     item.Role.RoleName == "Admin") ||
                 (user.StaffProfile != null &&
                  user.StaffProfile.IsActive &&
                  user.UserRoles.Any(item =>
                      item.Role.RoleName == "Receptionist"))))
            .Select(user => new
            {
                UserId = user.Id,
                IsAdmin = user.UserRoles.Any(item =>
                    item.Role.RoleName == "Admin")
            })
            .ToListAsync(ct);

        if (recipients.Count == 0)
        {
            return new DoctorScheduleAbsenceSubmissionResult(
                DateMatchesSchedule: true,
                RecipientCount: 0);
        }

        var room = effectiveRoom is null
            ? "Chưa phân phòng"
            : string.IsNullOrWhiteSpace(
                effectiveRoom.Location)
                ? $"{effectiveRoom.Code} - " +
                  effectiveRoom.Name
                : $"{effectiveRoom.Code} - " +
                  $"{effectiveRoom.Name} - " +
                  $"{effectiveRoom.Location}";

        var now = DateTime.UtcNow;
        var dayLabel = schedule.DayOfWeek switch
        {
            DayOfWeek.Monday => "Thứ Hai",
            DayOfWeek.Tuesday => "Thứ Ba",
            DayOfWeek.Wednesday => "Thứ Tư",
            DayOfWeek.Thursday => "Thứ Năm",
            DayOfWeek.Friday => "Thứ Sáu",
            DayOfWeek.Saturday => "Thứ Bảy",
            DayOfWeek.Sunday => "Chủ Nhật",
            _ => "Không xác định"
        };
        var substituteTag = activeOverride is not null ? " (ca trực thay)" : "";
        var message =
            $"BS. {reportingDoctor.FullName} báo bận ca {dayLabel}{substituteTag} " +
            $"({requestedDate:dd/MM/yyyy}, " +
            $"{effectiveStartTime:HH:mm} - {effectiveEndTime:HH:mm}) " +
            $"tại {room}. Lý do: {reason}";

        var notifications = recipients
            .Select(recipient => new UserNotification
            {
                UserId = recipient.UserId,
                SnapshotKey = Guid.NewGuid().ToString("N"),
                Kind = recipient.IsAdmin
                    ? "admin-doctor-schedule-absence"
                    : "receptionist-doctor-schedule-absence",
                TargetId = schedule.Id,
                Title = "Bác sĩ báo bận / xin nghỉ ca",
                Message = message,
                TimeUtc = now,
                TimeLabel = "Thời gian gửi",
                IsTask = false,
                CreatedAtUtc = now
            })
            .ToList();

        await db.UserNotifications.AddRangeAsync(
            notifications,
            ct);
        await db.SaveChangesAsync();

        return new DoctorScheduleAbsenceSubmissionResult(
            DateMatchesSchedule: true,
            RecipientCount: recipients.Count);
    }


    public async Task AddScheduleDispatchNotificationsAsync(
    int? substituteDoctorUserId,
    int? originalDoctorUserId,
    int scheduleId,
    string substituteDoctorName,
    string originalDoctorName,
    string roomName,
    DateOnly date,
    TimeOnly startTime,
    TimeOnly endTime,
    bool recurring,
    IReadOnlyCollection<DoctorScheduleDispatchPatientRecipient>
        patientRecipients,
    CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var dayLabel = date.DayOfWeek switch
        {
            DayOfWeek.Monday => "Thứ Hai",
            DayOfWeek.Tuesday => "Thứ Ba",
            DayOfWeek.Wednesday => "Thứ Tư",
            DayOfWeek.Thursday => "Thứ Năm",
            DayOfWeek.Friday => "Thứ Sáu",
            DayOfWeek.Saturday => "Thứ Bảy",
            DayOfWeek.Sunday => "Chủ Nhật",
            _ => "Không xác định"
        };
        var scopeLabel = recurring
            ? $"lịch cố định {dayLabel}"
            : $"{dayLabel} ngày {date:dd/MM/yyyy}";
        var notifications = new List<UserNotification>();

        if (originalDoctorUserId is > 0)
        {
            notifications.Add(new UserNotification
            {
                UserId = originalDoctorUserId.Value,
                SnapshotKey = Guid.NewGuid().ToString("N"),
                Kind = "doctor-schedule-dispatch",
                TargetId = scheduleId,
                Title = "Yêu cầu báo bận đã được duyệt điều phối",
                Message =
                    $"Admin đã duyệt báo bận của bạn và phân công BS. " +
                    $"{substituteDoctorName} trực thay ca {scopeLabel} " +
                    $"({startTime:HH:mm} - {endTime:HH:mm}) " +
                    $"tại {roomName}.",
                TimeUtc = now,
                TimeLabel = "Duyệt báo bận",
                IsTask = false,
                CreatedAtUtc = now
            });
        }

        if (substituteDoctorUserId is > 0)
        {
            notifications.Add(new UserNotification
            {
                UserId = substituteDoctorUserId.Value,
                SnapshotKey = Guid.NewGuid().ToString("N"),
                Kind = "doctor-schedule-dispatch",
                TargetId = scheduleId,
                Title = "Bạn được điều phối trực thay",
                Message =
                    $"Bạn được phân công trực thay BS. " +
                    $"{originalDoctorName} cho {scopeLabel} " +
                    $"({startTime:HH:mm} - {endTime:HH:mm}) " +
                    $"tại {roomName}.",
                TimeUtc = now,
                TimeLabel = "Điều phối lịch trực",
                IsTask = false,
                CreatedAtUtc = now
            });
        }

        foreach (var recipient in patientRecipients)
        {
            notifications.Add(new UserNotification
            {
                UserId = recipient.UserId,
                SnapshotKey = Guid.NewGuid().ToString("N"),
                Kind = "patient-appointment-doctor-change",
                TargetId = recipient.AppointmentId,
                Title = "Bác sĩ khám của bạn đã được điều phối",
                Message =
                    $"Lịch hẹn ngày {recipient.AppointmentDate:dd/MM/yyyy} " +
                    $"({startTime:HH:mm} - {endTime:HH:mm}) được chuyển " +
                    $"từ BS. {originalDoctorName} sang BS. " +
                    $"{substituteDoctorName}, tại {roomName}.",
                TimeUtc = now,
                TimeLabel = "Điều phối lịch khám",
                AppointmentId = recipient.AppointmentId,
                IsTask = false,
                CreatedAtUtc = now
            });
        }

        if (notifications.Count > 0)
        {
            await db.UserNotifications.AddRangeAsync(
                notifications,
                ct);
        }
    }

    public async Task AddScheduleNoSubstituteApprovedNotificationsAsync(
    int? originalDoctorUserId,
    int scheduleId,
    string originalDoctorName,
    string roomName,
    DateOnly date,
    TimeOnly startTime,
    TimeOnly endTime,
    int affectedAppointmentCount,
    CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var dayLabel = date.DayOfWeek switch
        {
            DayOfWeek.Monday => "Thứ Hai",
            DayOfWeek.Tuesday => "Thứ Ba",
            DayOfWeek.Wednesday => "Thứ Tư",
            DayOfWeek.Thursday => "Thứ Năm",
            DayOfWeek.Friday => "Thứ Sáu",
            DayOfWeek.Saturday => "Thứ Bảy",
            DayOfWeek.Sunday => "Chủ Nhật",
            _ => "Không xác định"
        };

        var notifications = new List<UserNotification>();

        // 1. Báo cho Bác sĩ xin nghỉ (khớp từ khóa để bật banner Đã duyệt trên /staff/profile)
        if (originalDoctorUserId is > 0)
        {
            notifications.Add(new UserNotification
            {
                UserId = originalDoctorUserId.Value,
                SnapshotKey = Guid.NewGuid().ToString("N"),
                Kind = "doctor-schedule-dispatch",
                TargetId = scheduleId,
                Title = "Yêu cầu báo bận đã được duyệt điều phối",
                Message =
                    $"Admin đã duyệt cho bạn nghỉ ca {dayLabel} ngày {date:dd/MM/yyyy} " +
                    $"({startTime:HH:mm} - {endTime:HH:mm}) tại {roomName} " +
                    $"(không bố trí bác sĩ trực thay, Lễ tân sẽ hỗ trợ dời lịch hẹn nếu có).",
                TimeUtc = now,
                TimeLabel = "Duyệt báo bận",
                IsTask = false,
                CreatedAtUtc = now
            });
        }

        // 2. Báo cho tất cả Lễ tân để dời lịch / đổi bác sĩ cho bệnh nhân
        var receptionistIds = await db.Users
            .AsNoTracking()
            .Where(u => u.IsActive && u.UserRoles.Any(r => r.Role.RoleName == "Receptionist"))
            .Select(u => u.Id)
            .ToListAsync(ct);

        foreach (var recUserId in receptionistIds)
        {
            notifications.Add(new UserNotification
            {
                UserId = recUserId,
                SnapshotKey = Guid.NewGuid().ToString("N"),
                Kind = "receptionist-doctor-schedule-absence",
                TargetId = scheduleId,
                Title = "Admin đã duyệt nghỉ ca (Không có BS trực thay)",
                Message =
                    $"BS. {originalDoctorName} báo bận ca {dayLabel} ({date:dd/MM/yyyy}, " +
                    $"{startTime:HH:mm} - {endTime:HH:mm}) tại {roomName} đã được duyệt nghỉ " +
                    $"và chưa có bác sĩ thay thế ({affectedAppointmentCount} lịch hẹn cần liên hệ dời lịch).",
                TimeUtc = now,
                TimeLabel = "Cần xử lý lịch hẹn",
                IsTask = true,
                CreatedAtUtc = now
            });
        }

        if (notifications.Count > 0)
        {
            await db.UserNotifications.AddRangeAsync(notifications, ct);
        }
    }


    public async Task AddPatientAppointmentScheduleChangeNotificationAsync(
        int? patientUserId,
        int appointmentId,
        string message,
        CancellationToken ct = default)
    {
        if (patientUserId is not > 0)
            return;

        var now = DateTime.UtcNow;

        await db.UserNotifications.AddAsync(
            new UserNotification
            {
                UserId = patientUserId.Value,
                SnapshotKey = Guid.NewGuid().ToString("N"),
                Kind = "patient-appointment-doctor-change",
                TargetId = appointmentId,
                AppointmentId = appointmentId,
                Title = "Lịch hẹn của bạn đã được cập nhật",
                Message = message,
                TimeUtc = now,
                TimeLabel = "Cập nhật lịch hẹn",
                IsTask = false,
                CreatedAtUtc = now
            },
            ct);
    }

    public async Task AddAppointmentChangeNotificationAsync(
        int? userId,
        int appointmentId,
        string kind,
        string title,
        string message,
        CancellationToken ct = default)
    {
        if (userId is not > 0)
            return;

        var now = DateTime.UtcNow;

        await db.UserNotifications.AddAsync(
            new UserNotification
            {
                UserId = userId.Value,
                SnapshotKey = Guid.NewGuid().ToString("N"),
                Kind = kind,
                TargetId = appointmentId,
                AppointmentId = appointmentId,
                Title = title,
                Message = message,
                TimeUtc = now,
                TimeLabel = "Cập nhật lịch hẹn",
                IsTask = false,
                CreatedAtUtc = now
            },
            ct);
    }

    public async Task AddReceptionistAppointmentChangeNotificationsAsync(
        int appointmentId,
        string kind,
        string title,
        string message,
        CancellationToken ct = default)
    {
        var userIds = await db.Users
            .AsNoTracking()
            .Where(user =>
                user.IsActive &&
                user.UserRoles.Any(userRole =>
                    userRole.Role.RoleName == "Receptionist"))
            .Select(user => user.Id)
            .ToListAsync(ct);

        var now = DateTime.UtcNow;
        var notifications = userIds
            .Select(userId => new UserNotification
            {
                UserId = userId,
                SnapshotKey = Guid.NewGuid().ToString("N"),
                Kind = kind,
                TargetId = appointmentId,
                AppointmentId = appointmentId,
                Title = title,
                Message = message,
                TimeUtc = now,
                TimeLabel = "Cập nhật lịch hẹn",
                IsTask = false,
                CreatedAtUtc = now
            })
            .ToList();

        if (notifications.Count > 0)
        {
            await db.UserNotifications.AddRangeAsync(
                notifications,
                ct);
        }
    }

    public Task<int> GetUnreadDoctorScheduleNotificationCountAsync(
        int userId,
        CancellationToken ct = default)
    {
        return db.DoctorScheduleNotifications
            .AsNoTracking()
            .CountAsync(
                notification =>
                    notification.DoctorUserId == userId &&
                    !notification.IsRead,
                ct);
    }

    public async Task<bool> MarkDoctorScheduleNotificationReadAsync(
        int userId,
        int notificationId,
        DateTime readAtUtc,
        CancellationToken ct = default)
    {
        var notification = await db.DoctorScheduleNotifications
            .FirstOrDefaultAsync(
                item =>
                    item.Id == notificationId &&
                    item.DoctorUserId == userId,
                ct);

        if (notification is null)
            return false;

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAtUtc = readAtUtc;
            await db.SaveChangesAsync(ct);
        }

        return true;
    }

    public async Task<int> MarkAllDoctorScheduleNotificationsReadAsync(
        int userId,
        DateTime readAtUtc,
        CancellationToken ct = default)
    {
        return await db.DoctorScheduleNotifications
            .Where(
                notification =>
                    notification.DoctorUserId == userId &&
                    !notification.IsRead)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        notification => notification.IsRead,
                        true)
                    .SetProperty(
                        notification => notification.ReadAtUtc,
                        readAtUtc),
                ct);
    }

    public async Task<List<UserNotification>>
        SyncNotificationSnapshotsAsync(
            int userId,
            IReadOnlyCollection<NotificationSnapshot> snapshots,
            CancellationToken ct = default)
    {
        var uniqueSnapshots = snapshots
            .DistinctBy(snapshot => snapshot.Key)
            .ToList();

        if (uniqueSnapshots.Count == 0)
            return [];

        var keys = uniqueSnapshots
            .Select(snapshot => snapshot.Key)
            .ToArray();

        for (var attempt = 0; attempt < 3; attempt++)
        {
            var existing = await db.UserNotifications
                .AsNoTracking()
                .Where(notification =>
                    notification.UserId == userId &&
                    keys.Contains(notification.SnapshotKey))
                .ToDictionaryAsync(
                    notification => notification.SnapshotKey,
                    ct);

            var added = uniqueSnapshots
                .Where(snapshot =>
                    !existing.ContainsKey(snapshot.Key))
                .Select(snapshot =>
                {
                    var source = snapshot.Notification;
                    return new UserNotification
                    {
                        UserId = userId,
                        SnapshotKey = snapshot.Key,
                        Kind = source.Kind,
                        TargetId = source.TargetId,
                        Title = source.Title,
                        Message = source.Message,
                        TimeUtc = source.TimeUtc,
                        TimeLabel = source.TimeLabel,
                        AppointmentId = source.AppointmentId,
                        IsTask = source.IsTask,
                        CreatedAtUtc = DateTime.UtcNow
                    };
                })
                .ToList();

            if (added.Count == 0)
                return uniqueSnapshots
                    .Select(snapshot => existing[snapshot.Key])
                    .ToList();

            await db.UserNotifications.AddRangeAsync(
                added,
                ct);

            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex)
                when (IsUniqueConstraintViolation(ex) &&
                      attempt < 2)
            {
                foreach (var notification in added)
                    db.Entry(notification).State =
                        EntityState.Detached;
            }
        }

        var synchronized = await db.UserNotifications
            .AsNoTracking()
            .Where(notification =>
                notification.UserId == userId &&
                keys.Contains(notification.SnapshotKey))
            .ToListAsync(ct);

        if (synchronized.Count != uniqueSnapshots.Count)
        {
            throw new InvalidOperationException(
                "Could not synchronize notification snapshots.");
        }

        return synchronized;
    }

    private static bool IsUniqueConstraintViolation(
        DbUpdateException exception) =>
        exception.GetBaseException() is SqlException sqlException &&
        sqlException.Number is 2601 or 2627;

    public Task<List<UserNotification>> GetNotificationHistoryAsync(
        int userId,
        int limit,
        CancellationToken ct = default)
    {
        var safeLimit = Math.Clamp(limit, 1, 100);

        return db.UserNotifications
            .AsNoTracking()
            .Where(notification =>
                notification.UserId == userId)
            .OrderByDescending(notification =>
                notification.CreatedAtUtc)
            .ThenByDescending(notification =>
                notification.Id)
            .Take(safeLimit)
            .ToListAsync(ct);
    }

    public Task<int> GetUnreadNotificationCountAsync(
        int userId,
        CancellationToken ct = default)
    {
        return db.UserNotifications
            .AsNoTracking()
            .CountAsync(
                notification =>
                    notification.UserId == userId &&
                    !notification.IsRead,
                ct);
    }

    public async Task<bool> MarkNotificationReadAsync(
        int userId,
        int notificationId,
        DateTime readAtUtc,
        CancellationToken ct = default)
    {
        var notification = await db.UserNotifications
            .FirstOrDefaultAsync(
                item =>
                    item.Id == notificationId &&
                    item.UserId == userId,
                ct);

        if (notification is null)
            return false;

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAtUtc = readAtUtc;
            await db.SaveChangesAsync(ct);
        }

        return true;
    }

    public Task<int> MarkAllNotificationsReadAsync(
        int userId,
        DateTime readAtUtc,
        CancellationToken ct = default)
    {
        return db.UserNotifications
            .Where(notification =>
                notification.UserId == userId &&
                !notification.IsRead)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        notification => notification.IsRead,
                        true)
                    .SetProperty(
                        notification => notification.ReadAtUtc,
                        readAtUtc),
                ct);
    }

    // =====================================================
    // ADMIN
    // =====================================================

    private async Task LoadAdminAsync(List<NotificationReadModel> result, NotificationAccess access, CancellationToken ct)
    {
        // -------------------------------------------------
        // THUỐC SẮP HẾT / HẾT KHẢ DỤNG
        // -------------------------------------------------

        if (access.Has("medications.read"))
        {
            var medications = await db.Medications
                .AsNoTracking()
                .Where(m =>
                    m.IsActive &&
                    m.Stock - m.ReservedStock
                        <= m.LowStockThreshold)
                .Select(m => new
                {
                    m.Id,
                    m.Name,
                    Available = m.Stock - m.ReservedStock,
                    m.LowStockThreshold
                })
                .ToListAsync(ct);

            foreach (var item in medications)
            {
                result.Add(new NotificationReadModel(
                    Kind: "admin-stock",
                    TargetId: item.Id,
                    Title: item.Available <= 0
                        ? "Thuốc đã hết khả dụng"
                        : "Thuốc sắp hết khả dụng",
                    Message:
                        $"{item.Name} — khả dụng: " +
                        $"{item.Available}, ngưỡng cảnh báo: " +
                        $"{item.LowStockThreshold}."
                ));
            }
        }

        // -------------------------------------------------
        // BÁC SĨ CHƯA LIÊN KẾT TÀI KHOẢN
        // -------------------------------------------------

        if (access.Has("users.read"))
        {
            var doctors = await db.Doctors
                .AsNoTracking()
                .Where(d =>
                    d.IsActive &&
                    d.UserId == null)
                .Select(d => new
                {
                    d.Id,
                    d.FullName,
                    d.Specialty
                })
                .ToListAsync(ct);

            foreach (var item in doctors)
            {
                result.Add(new NotificationReadModel(
                    Kind: "admin-doctor-account",
                    TargetId: item.Id,
                    Title: "Bác sĩ chưa có tài khoản",
                    Message:
                        $"{item.FullName} — {item.Specialty}. " +
                        "Cần tạo và liên kết tài khoản."
                ));
            }
        }
    }

    // =====================================================
    // RECEPTIONIST
    // =====================================================

    private async Task LoadReceptionistAsync(List<NotificationReadModel> result, NotificationAccess access, CancellationToken ct)
    {
        // -------------------------------------------------
        // LỊCH HẸN HÔM NAY CHƯA CHECK-IN
        // -------------------------------------------------

        var vietnamToday = DateTimeOffset.UtcNow
            .ToOffset(TimeSpan.FromHours(7))
            .Date;

        var fromUtc = DateTime.SpecifyKind(
            vietnamToday.AddHours(-7),
            DateTimeKind.Utc);

        var toUtc = fromUtc.AddDays(1);

        if (access.Has("appointments.read"))
        {
            var appointments = await db.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.Status == AppointmentStatus.Booked &&
                    a.AppointmentDate >= fromUtc &&
                    a.AppointmentDate < toUtc)
                .Select(a => new
                {
                    a.Id,
                    a.AppointmentDate,
                    PatientName = a.Patient.FullName
                })
                .ToListAsync(ct);

            foreach (var item in appointments)
            {
                result.Add(new NotificationReadModel(
                    Kind: "receptionist-checkin",
                    TargetId: item.Id,
                    Title: "Lịch hẹn chờ Check-in",
                    Message:
                        $"Bệnh nhân {item.PatientName} — " +
                        $"lịch khám #{item.Id}.",
                    TimeUtc: item.AppointmentDate,
                    TimeLabel: "Giờ hẹn khám",
                    AppointmentId: item.Id
                ));
            }
        }

        if (!access.Has("invoices.read"))
            return;

        // -------------------------------------------------
        // LỊCH KHÁM CHỜ LẬP HÓA ĐƠN
        // Dùng lại chính repository của module Billing.
        // -------------------------------------------------

        var pendingInvoices =
            await billing.GetPendingInvoiceAppointmentsAsync(ct);

        foreach (var item in pendingInvoices)
        {
            result.Add(new NotificationReadModel(
                Kind: "receptionist-create-invoice",
                TargetId: item.AppointmentId,
                Title: "Hồ sơ chờ lập hóa đơn",
                Message:
                    $"Bệnh nhân {item.PatientName} — " +
                    $"lịch khám #{item.AppointmentId} " +
                    "đã đủ điều kiện lập hóa đơn.",
                AppointmentId: item.AppointmentId
            ));
        }

        // -------------------------------------------------
        // HÓA ĐƠN CHƯA THANH TOÁN / THANH TOÁN MỘT PHẦN
        // -------------------------------------------------

        var invoices = await db.Invoices
            .AsNoTracking()
            .Where(i =>
                i.Status == InvoiceStatus.Unpaid ||
                i.Status == InvoiceStatus.PartiallyPaid)
            .Select(i => new
            {
                i.Id,
                i.CreatedAt,
                i.AppointmentId,
                PatientName = i.Appointment.Patient.FullName,

                Remaining =
                    i.TotalAmount -
                    (i.Payments.Sum(p => (decimal?)p.Amount) ?? 0m)
            })
            .ToListAsync(ct);

        foreach (var item in invoices)
        {
            if (item.Remaining <= 0)
                continue;

            result.Add(new NotificationReadModel(
                Kind: "receptionist-payment",
                TargetId: item.Id,
                Title: "Hóa đơn chờ thanh toán",
                Message:
                    $"Hóa đơn #{item.Id} — " +
                    $"{item.PatientName}. " +
                    $"Còn phải thu {Money(item.Remaining)}.",
                TimeUtc: item.CreatedAt,
                TimeLabel: "Ngày lập hóa đơn",
                AppointmentId: item.AppointmentId
            ));
        }
    }

    // =====================================================
    // DOCTOR
    // =====================================================

    private async Task LoadDoctorAsync(int userId, List<NotificationReadModel> result, NotificationAccess access, CancellationToken ct)
    {
        var scheduleNotifications = await db.DoctorScheduleNotifications
            .AsNoTracking()
            .Where(notification =>
                notification.DoctorUserId == userId)
            .OrderByDescending(notification =>
                notification.CreatedAtUtc)
            .ThenByDescending(notification =>
                notification.Id)
            .Take(30)
            .ToListAsync(ct);

        foreach (var notification in scheduleNotifications)
        {
            result.Add(new NotificationReadModel(
                Kind: "doctor-schedule-change",
                TargetId: notification.DoctorScheduleId,
                Title: notification.Title,
                Message: notification.Message,
                TimeUtc: notification.CreatedAtUtc,
                IsTask: false,
                IsRead: notification.IsRead,
                NotificationId: notification.Id
            ));
        }

        // -------------------------------------------------
        // LỄ TÂN ĐÃ CHECK-IN
        // Chỉ bác sĩ được phân công mới nhìn thấy.
        // -------------------------------------------------

        if (access.Has("appointments.read"))
        {
            var waiting = await db.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.Doctor.UserId == userId &&
                    a.Doctor.IsActive &&
                    a.Status == AppointmentStatus.Waiting)
                .Select(a => new
                {
                    a.Id,
                    a.AppointmentDate,
                    PatientName = a.Patient.FullName
                })
                .ToListAsync(ct);

            foreach (var item in waiting)
            {
                result.Add(new NotificationReadModel(
                    Kind: "doctor-waiting",
                    TargetId: item.Id,
                    Title: "Bệnh nhân đang chờ khám",
                    Message:
                        $"Lễ tân đã Check-in bệnh nhân " +
                        $"{item.PatientName} — lịch khám #{item.Id}.",
                    TimeUtc: item.AppointmentDate,
                    TimeLabel: "Giờ hẹn khám",
                    AppointmentId: item.Id
                ));
            }
        }

        if (!access.Has("medicalrecords.read"))
            return;

        // -------------------------------------------------
        // HỒ SƠ KHÁM CHỜ XỬ LÝ
        //
        // Không tạo thông báo yêu cầu bác sĩ hoàn thành
        // khi vẫn còn xét nghiệm hoặc dịch vụ đang thực hiện.
        // -------------------------------------------------

        var records = await db.MedicalRecords
            .AsNoTracking()
            .Where(r =>
                r.Appointment.Doctor.UserId == userId &&
                r.Appointment.Doctor.IsActive &&
                r.Appointment.Status == AppointmentStatus.InProgress &&
                r.Status == MedicalRecordStatus.Draft)
            .Where(r =>
                !r.ServiceOrders.Any(o =>
                    o.Status != ServiceOrderStatus.Completed &&
                    o.Status != ServiceOrderStatus.Cancelled))
            .Select(r => new
            {
                r.Id,
                r.AppointmentId,
                r.CreatedAt,

                PatientName =
                    r.Appointment.Patient.FullName,

                HasConfirmedResults =
                    r.ServiceOrders.Any(o =>
                        o.Status == ServiceOrderStatus.Completed &&
                        o.LabResult != null &&
                        o.LabResult.Status == LabResultStatus.Confirmed),

                HasDraftPrescription =
                    r.Prescription != null &&
                    r.Prescription.Status == PrescriptionStatus.Draft
            })
            .ToListAsync(ct);

        // Lấy thời điểm xác nhận xét nghiệm thực tế.

        var recordIds = records
            .Where(r => r.HasConfirmedResults)
            .Select(r => r.Id)
            .ToArray();

        var confirmedTimes = await db.LabResults
            .AsNoTracking()
            .Where(l =>
                recordIds.Contains(l.ServiceOrder.MedicalRecordId) &&
                l.ServiceOrder.Status == ServiceOrderStatus.Completed &&
                l.Status == LabResultStatus.Confirmed)
            .GroupBy(l => l.ServiceOrder.MedicalRecordId)
            .Select(g => new
            {
                RecordId = g.Key,
                ConfirmedAt = g.Max(l => l.ConfirmedAt)
            })
            .ToDictionaryAsync(
                x => x.RecordId,
                x => x.ConfirmedAt,
                ct);

        foreach (var item in records)
        {
            confirmedTimes.TryGetValue(
                item.Id,
                out var confirmedAt);

            if (item.HasDraftPrescription &&
                access.Has("prescriptions.read"))
            {
                result.Add(new NotificationReadModel(
                    Kind: "doctor-prescription",
                    TargetId: item.Id,
                    Title: "Đơn thuốc chờ xác nhận",
                    Message:
                        $"Hồ sơ #{item.Id} — {item.PatientName}. " +
                        "Cần xác nhận đơn thuốc trước khi hoàn tất.",
                    AppointmentId: item.AppointmentId
                ));

                continue;
            }

            if (item.HasConfirmedResults &&
                access.Has("labresults.read"))
            {
                result.Add(new NotificationReadModel(
                    Kind: "doctor-lab-result",
                    TargetId: item.Id,
                    Title: "Đã có kết quả xét nghiệm",
                    Message:
                        $"Kỹ thuật viên đã xác nhận kết quả " +
                        $"hồ sơ #{item.Id} của {item.PatientName}. " +
                        "Hãy xem kết quả và hoàn tất hồ sơ.",
                    TimeUtc: confirmedAt,
                    TimeLabel: "Xác nhận kết quả",
                    AppointmentId: item.AppointmentId
                ));
            }
            else
            {
                result.Add(new NotificationReadModel(
                    Kind: "doctor-medical-record",
                    TargetId: item.Id,
                    Title: "Hồ sơ khám chưa hoàn thành",
                    Message:
                        $"Hồ sơ #{item.Id} — {item.PatientName}. " +
                        "Cần kiểm tra và hoàn thành hồ sơ khám.",
                    TimeUtc: item.CreatedAt,
                    TimeLabel: "Ngày tạo hồ sơ",
                    AppointmentId: item.AppointmentId
                ));
            }
        }
    }

    // =====================================================
    // TECHNICIAN
    // =====================================================

    private async Task LoadTechnicianAsync(int userId, List<NotificationReadModel> result, NotificationAccess access, CancellationToken ct)
    {
        if (!access.Has("serviceorders.read"))
            return;

        var orders = await db.ServiceOrders
            .AsNoTracking()
            .Where(o =>
                o.Service.RequiresLabResult &&
                o.MedicalRecord.Status == MedicalRecordStatus.Draft &&
                o.MedicalRecord.Appointment.Status ==
                    AppointmentStatus.InProgress)
            .Where(o =>
                o.Status == ServiceOrderStatus.Ordered ||

                (
                    o.Status == ServiceOrderStatus.InProgress &&
                    o.LabResult != null &&
                    o.LabResult.Status == LabResultStatus.Draft &&
                    o.LabResult.TechnicianUserId == userId
                ))
            .Select(o => new
            {
                o.Id,
                o.OrderedAt,
                o.MedicalRecordId,
                o.LabRequestId,
                o.Status,

                ServiceName = o.Service.Name,

                DoctorName =
                    o.MedicalRecord.Appointment.Doctor.FullName
            })
            .ToListAsync(ct);

        foreach (var item in orders)
        {
            var isDraft =
                item.Status == ServiceOrderStatus.InProgress;

            result.Add(new NotificationReadModel(
                Kind: "technician-lab-order",
                TargetId: item.Id,

                Title: isDraft
                    ? "Kết quả xét nghiệm chờ xác nhận"
                    : "Có chỉ định xét nghiệm mới",

                Message:
                    $"BS. {item.DoctorName} chỉ định " +
                    $"{item.ServiceName} — hồ sơ " +
                    $"#{item.MedicalRecordId}.",

                TimeUtc: item.OrderedAt,
                TimeLabel: "Thời điểm chỉ định"
            ));
        }
    }

    // =====================================================
    // PHARMACIST
    // =====================================================

    private async Task LoadPharmacistAsync(List<NotificationReadModel> result, NotificationAccess access, CancellationToken ct)
    {
        if (!access.Has("prescriptions.read"))
            return;

        var prescriptions = await db.Prescriptions
            .AsNoTracking()
            .Where(p =>
                p.Status == PrescriptionStatus.Confirmed &&
                p.MedicalRecord.Status == MedicalRecordStatus.Completed &&
                p.MedicalRecord.Appointment.Status ==
                    AppointmentStatus.Completed &&
                p.Details.Any() &&
                !p.Details.Any(d => d.Dispensations.Any()))
            .Select(p => new
            {
                p.Id,
                p.CreatedAt,

                AppointmentId =
                    p.MedicalRecord.AppointmentId,

                PatientName =
                    p.MedicalRecord.Appointment.Patient.FullName,

                DoctorName =
                    p.MedicalRecord.Appointment.Doctor.FullName,

                MedicationCount = p.Details.Count()
            })
            .ToListAsync(ct);

        foreach (var item in prescriptions)
        {
            result.Add(new NotificationReadModel(
                Kind: "pharmacist-dispense",
                TargetId: item.Id,
                Title: "Đơn thuốc chờ cấp phát",
                Message:
                    $"BS. {item.DoctorName} — đơn #{item.Id} " +
                    $"của {item.PatientName}, gồm " +
                    $"{item.MedicationCount} loại thuốc.",
                TimeUtc: item.CreatedAt,
                TimeLabel: "Ngày kê đơn",
                AppointmentId: item.AppointmentId
            ));
        }
    }

    // =====================================================
    // PATIENT
    // =====================================================

    private async Task LoadPatientAsync(int userId, List<NotificationReadModel> result, CancellationToken ct)
    {
        // -------------------------------------------------
        // HÓA ĐƠN CẦN THANH TOÁN
        // Chỉ lấy hóa đơn thuộc chính bệnh nhân.
        // -------------------------------------------------

        var invoices = await db.Invoices
            .AsNoTracking()
            .Where(i =>
                i.Appointment.Patient.UserId == userId &&
                (
                    i.Status == InvoiceStatus.Unpaid ||
                    i.Status == InvoiceStatus.PartiallyPaid
                ))
            .Select(i => new
            {
                i.Id,
                i.CreatedAt,
                i.AppointmentId,

                Remaining =
                    i.TotalAmount -
                    (i.Payments.Sum(p => (decimal?)p.Amount) ?? 0m)
            })
            .ToListAsync(ct);

        foreach (var item in invoices)
        {
            if (item.Remaining <= 0)
                continue;

            result.Add(new NotificationReadModel(
                Kind: "patient-payment",
                TargetId: item.Id,
                Title: "Bạn có hóa đơn cần thanh toán",
                Message:
                    $"Hóa đơn #{item.Id} còn phải thanh toán " +
                    $"{Money(item.Remaining)}.",
                TimeUtc: item.CreatedAt,
                TimeLabel: "Ngày lập hóa đơn",
                AppointmentId: item.AppointmentId
            ));
        }

        // -------------------------------------------------
        // CẬP NHẬT THÔNG TIN TRONG 30 NGÀY GẦN ĐÂY
        // Không tính vào số công việc đang chờ.
        // -------------------------------------------------

        var since = DateTime.UtcNow.AddDays(-30);

        // Hồ sơ khám đã hoàn thành.

        var records = await db.MedicalRecords
            .AsNoTracking()
            .Where(r =>
                r.Appointment.Patient.UserId == userId &&
                r.Status == MedicalRecordStatus.Completed &&
                r.Appointment.Status == AppointmentStatus.Completed &&
                r.CreatedAt >= since)
            .Select(r => new
            {
                r.Id,
                r.CreatedAt,
                r.AppointmentId,

                DoctorName =
                    r.Appointment.Doctor.FullName
            })
            .OrderByDescending(r => r.CreatedAt)
            .Take(30)
            .ToListAsync(ct);

        foreach (var item in records)
        {
            result.Add(new NotificationReadModel(
                Kind: "patient-medical-record",
                TargetId: item.Id,
                Title: "Hồ sơ khám đã hoàn thành",
                Message:
                    $"BS. {item.DoctorName} đã hoàn thành " +
                    $"hồ sơ khám #{item.Id}.",
                TimeUtc: item.CreatedAt,
                TimeLabel: "Ngày tạo hồ sơ",
                AppointmentId: item.AppointmentId,
                IsTask: false
            ));
        }

        // Kết quả xét nghiệm được phép công bố.

        var labs = await db.LabResults
            .AsNoTracking()
            .Where(l =>
                l.Status == LabResultStatus.Confirmed &&
                l.ConfirmedAt >= since &&
                l.ServiceOrder.Status ==
                    ServiceOrderStatus.Completed &&
                l.ServiceOrder.MedicalRecord.Status ==
                    MedicalRecordStatus.Completed &&
                l.ServiceOrder.MedicalRecord.Appointment.Status ==
                    AppointmentStatus.Completed &&
                l.ServiceOrder.MedicalRecord.Appointment.Patient.UserId
                    == userId)
            .Select(l => new
            {
                l.Id,
                l.ConfirmedAt,
                ServiceName = l.ServiceOrder.Service.Name
            })
            .OrderByDescending(l => l.ConfirmedAt)
            .Take(30)
            .ToListAsync(ct);

        foreach (var item in labs)
        {
            result.Add(new NotificationReadModel(
                Kind: "patient-lab-result",
                TargetId: item.Id,
                Title: "Bạn đã có kết quả xét nghiệm",
                Message:
                    $"Kết quả {item.ServiceName} đã được xác nhận.",
                TimeUtc: item.ConfirmedAt,
                TimeLabel: "Xác nhận kết quả",
                IsTask: false
            ));
        }

        // Đơn thuốc đã được cấp đủ.

        var dispensed = await db.Prescriptions
            .AsNoTracking()
            .Where(p =>
                p.MedicalRecord.Appointment.Patient.UserId == userId &&
                p.MedicalRecord.Status == MedicalRecordStatus.Completed &&
                p.MedicalRecord.Appointment.Status ==
                    AppointmentStatus.Completed &&
                p.Status == PrescriptionStatus.Confirmed &&
                p.Details.Any() &&
                !p.Details.Any(d =>
                    (d.Dispensations.Sum(x =>
                        (int?)x.QuantityDispensed) ?? 0) != d.Quantity))
            .SelectMany(p =>
                p.Details.SelectMany(d =>
                    d.Dispensations
                        .Where(x => x.DispensedAt >= since)
                        .Select(x => new
                        {
                            PrescriptionId = p.Id,
                            x.DispensedAt
                        })))
            .ToListAsync(ct);

        foreach (var group in dispensed.GroupBy(x => x.PrescriptionId))
        {
            result.Add(new NotificationReadModel(
                Kind: "patient-dispensed",
                TargetId: group.Key,
                Title: "Đơn thuốc đã được cấp phát",
                Message:
                    $"Dược sĩ đã hoàn tất cấp phát đơn thuốc #{group.Key}.",
                TimeUtc: group.Max(x => x.DispensedAt),
                TimeLabel: "Hoàn tất cấp phát",
                IsTask: false
            ));
        }

        // Hóa đơn đã thanh toán.

        var paid = await db.Invoices
            .AsNoTracking()
            .Where(i =>
                i.Appointment.Patient.UserId == userId &&
                i.Status == InvoiceStatus.Paid)
            .SelectMany(i =>
                i.Payments
                    .Where(p => p.PaidAt >= since)
                    .Select(p => new
                    {
                        InvoiceId = i.Id,
                        p.PaidAt
                    }))
            .ToListAsync(ct);

        foreach (var group in paid.GroupBy(x => x.InvoiceId))
        {
            result.Add(new NotificationReadModel(
                Kind: "patient-paid",
                TargetId: group.Key,
                Title: "Thanh toán thành công",
                Message:
                    $"Hóa đơn #{group.Key} đã được thanh toán đầy đủ.",
                TimeUtc: group.Max(x => x.PaidAt),
                TimeLabel: "Thời điểm thanh toán",
                IsTask: false
            ));
        }
    }

    // =====================================================
    // HELPERS
    // =====================================================

    private static string Money(decimal value)
    {
        return value.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN")
        ) + " đ";
    }
}