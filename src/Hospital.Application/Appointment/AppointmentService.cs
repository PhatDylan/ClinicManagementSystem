using Hospital.Application.Common;
using Hospital.Application.ConsultationRooms;
using Hospital.Application.Interfaces;
using Hospital.Domain.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Hospital.Application.Appointments;

public sealed class AppointmentService(
    IAppointmentRepository repo,
    IConsultationRoomRepository roomRepo,
    INotificationRepository notificationRepo,
    IEmailService emailService,
    ILogger<AppointmentService> logger)
    : IAppointmentService
{
    // ==================== SETTINGS ====================

    private const int BookingDurationMinutes = 30;
    private const int BookingSlotStepMinutes = 15;
    private const int BookingWindowDays = 30;

    private static readonly TimeZoneInfo VietnamTime =
        TimeZoneInfo.FindSystemTimeZoneById(
            "Asia/Ho_Chi_Minh");

    private static DateTime VietnamToday =>
        TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow, VietnamTime).Date;

    private static DateOnly Today =>
        DateOnly.FromDateTime(VietnamToday);

    // ==================== HELPERS ====================

    private static DateTime Utc(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static DateTime? UtcNullable(DateTime? value) =>
        value.HasValue ? Utc(value.Value) : null;

    private static DateTime ToVietnamTime(DateTime utcDate) =>
        TimeZoneInfo.ConvertTimeFromUtc(
            Utc(utcDate), VietnamTime);

    private static DateTimeOffset ToVietnamOffset(
        DateTime localDate)
    {
        var local = DateTime.SpecifyKind(
            localDate, DateTimeKind.Unspecified);

        return new DateTimeOffset(
            local,
            VietnamTime.GetUtcOffset(local));
    }

    private static bool IsFollowUp(Appointment a) =>
        a.PreviousMedicalRecordId.HasValue;

    private static bool IsOccupied(AppointmentStatus status) =>
        status is AppointmentStatus.Booked
            or AppointmentStatus.Waiting
            or AppointmentStatus.InProgress;

    private static bool CanReceptionistManage(
        AppointmentStatus status) =>
        status is AppointmentStatus.Booked
            or AppointmentStatus.Waiting
            or AppointmentStatus.InProgress;

    private static bool HasAssignedRoom(DoctorSchedule schedule)
    {
        return schedule.ConsultationRoomId.HasValue &&
               schedule.ConsultationRoom?.IsActive == true;
    }

    private static string? RoomName(DoctorSchedule schedule)
    {
        return schedule.ConsultationRoom is null

            ? null

            : ConsultationRoomService.DisplayName(
                schedule.ConsultationRoom);
    }

    private static bool PreviousRecordCompleted(Appointment a)
    {
        var previous = a.PreviousMedicalRecord;

        return previous is not null &&
               previous.Status == MedicalRecordStatus.Completed &&
               previous.Appointment is not null &&
               previous.Appointment.Status ==
                   AppointmentStatus.Completed &&
               previous.Appointment.PatientId == a.PatientId;
    }


    private static bool CanConfirm(Appointment a)
    {
        return IsFollowUp(a) &&
               a.Status == AppointmentStatus.PendingFollowUp &&
               a.FollowUpProposedDate.HasValue &&
               a.FollowUpProposedDate.Value >= Today &&
               a.Doctor?.IsActive == true &&
               PreviousRecordCompleted(a);
    }

    private static bool CanReschedule(Appointment a)
    {
        return IsFollowUp(a) &&
               a.Status == AppointmentStatus.Booked &&
               a.FollowUpConfirmedAt.HasValue &&
               ToVietnamTime(a.AppointmentDate).Date >=
                   VietnamToday &&
               a.Doctor?.IsActive == true &&
               PreviousRecordCompleted(a);
    }

    private static bool CanReceptionistRescheduleFollowUp(
        Appointment appointment)
    {
        return IsFollowUp(appointment) &&
               IsOccupied(appointment.Status) &&
               appointment.FollowUpConfirmedAt.HasValue &&
               ToVietnamTime(appointment.AppointmentDate).Date >=
                   VietnamToday &&
               appointment.Doctor?.IsActive == true &&
               PreviousRecordCompleted(appointment);
    }

    // ==================== SAFE TRANSACTION ====================

    private async Task<ApiResponse<T>> WriteAsync<T>(
        Func<Task<ApiResponse<T>>> action)
    {
        try
        {
            return await repo.InTransactionAsync(action);
        }
        catch (AppointmentBookingConflictException)
        {
            return ApiResponse<T>.Fail(
                "Dữ liệu ca làm việc, phòng khám hoặc lịch hẹn " +
                "vừa được thay đổi. Vui lòng tải lại và thử lại.",
                409);
        }
    }

    // ==================== MAP SCHEDULE ====================

    private static DoctorScheduleDto Map(DoctorSchedule s) =>
        new()
        {
            Id = s.Id,
            DoctorId = s.DoctorId,
            DayOfWeek = s.DayOfWeek,
            StartTime = s.StartTime,
            EndTime = s.EndTime,
            IsActive = s.IsActive,

            ConsultationRoomId = s.ConsultationRoomId,

            ClinicRoom = RoomName(s)
        };

    // ==================== MAP APPOINTMENT ====================

    private static AppointmentDto Map(Appointment a) =>
        new()
        {
            Id = a.Id,
            PatientId = a.PatientId,
            DoctorId = a.DoctorId,

            AppointmentDate = Utc(a.AppointmentDate),

            DurationMinutes = a.DurationMinutes,
            Status = a.Status,

            Source = IsFollowUp(a)
                ? AppointmentSource.FollowUp
                : a.Source,

            Notes = a.Notes,

            PatientName = a.Patient?.FullName
                ?? $"Bệnh nhân #{a.PatientId}",

            PatientDateOfBirth = a.Patient?.DateOfBirth,
            PatientGender = a.Patient?.Gender,

            DoctorName = a.Doctor?.FullName ?? "",
            DoctorSpecialty = a.Doctor?.Specialty ?? "",

            // Không lấy a.Doctor.ClinicRoom.
            // Chỉ đọc thông tin đã lưu khi đặt lịch.

            DoctorScheduleId = a.DoctorScheduleId,

            ConsultationRoomId = a.ConsultationRoomId,

            ClinicRoomSnapshot = a.ClinicRoomSnapshot,

            MedicalRecordId = a.MedicalRecord?.Id,

            PreviousMedicalRecordId =
                a.PreviousMedicalRecordId,

            FollowUpProposedDate =
                a.FollowUpProposedDate,

            FollowUpNotes = a.FollowUpNotes,

            IsFreeFollowUp = a.IsFreeFollowUp,

            FollowUpRequestedAt =
                UtcNullable(a.FollowUpRequestedAt),

            FollowUpConfirmedAt =
                UtcNullable(a.FollowUpConfirmedAt),

            FollowUpConfirmedByUserId =
                a.FollowUpConfirmedByUserId,

            FollowUpReminderSentAt =
                UtcNullable(a.FollowUpReminderSentAt),

            CheckedInAt = UtcNullable(a.CheckedInAt),

            CancellationReason = a.CancellationReason,

            FollowUpAppointmentDate =
                IsFollowUp(a) &&
                a.FollowUpConfirmedAt.HasValue

                    ? Utc(a.AppointmentDate)

                    : null,

            PreviousMedicalRecordCompleted =
                PreviousRecordCompleted(a),

            CanConfirmFollowUp = CanConfirm(a),

            CanRescheduleFollowUp = CanReschedule(a),

            RegisteredServices = a.RegisteredServices
                .Select(r => new AppointmentRegisteredServiceDto
                {
                    Id = r.Id,
                    ServiceId = r.ServiceId,
                    ServiceName = r.Service.Name,
                    ReferencePrice = r.Service.Price,
                    RegisteredAt = Utc(r.RegisteredAt)
                })
                .OrderBy(r => r.ServiceName)
                .ToList()
        };

    // ==================== GET ALL SCHEDULES ====================

    public async Task<ApiResponse<List<DoctorScheduleDto>>>
        GetAllSchedulesAsync()
    {
        var schedules = await repo.GetAllSchedulesAsync();

        return ApiResponse<List<DoctorScheduleDto>>.Ok(
            schedules.Select(Map).ToList());
    }

    public async Task<ApiResponse<List<DoctorScheduleDto>>>
    GetSchedulesAsync(int doctorId)
    {
        var doctor = await repo.GetDoctorAsync(doctorId);

        if (doctor is null || !doctor.IsActive)
        {
            return ApiResponse<List<DoctorScheduleDto>>.Fail(
                "Không tìm thấy bác sĩ hoạt động.", 404);
        }

        var schedules = await repo.GetSchedulesAsync(doctorId);

        var result = schedules
            .Where(s => s.IsActive)
            .Select(Map)
            .ToList();

        // Lấy thêm các ca mà bác sĩ này được Admin điều phối trực thay
        var substitutes = await repo.GetDoctorSubstituteOverridesAsync(doctorId, Today);
        foreach (var sub in substitutes)
        {
            result.Add(new DoctorScheduleDto
            {
                Id = sub.DoctorScheduleId,
                DoctorId = doctorId,
                DayOfWeek = sub.Date.DayOfWeek,
                StartTime = sub.StartTime,
                EndTime = sub.EndTime,
                IsActive = true,
                ConsultationRoomId = sub.ConsultationRoomId,
                ClinicRoom = sub.ConsultationRoom is null
                    ? null
                    : ConsultationRoomService.DisplayName(sub.ConsultationRoom),
                IsSubstitute = true,
                SubstituteDate = sub.Date
            });
        }

        return ApiResponse<List<DoctorScheduleDto>>.Ok(result);
    }


    // =====================================================
    // VALIDATE ROOM AND WORK SCHEDULE
    // =====================================================

    private async Task<string?> GetScheduleConflictAsync(
        SaveDoctorScheduleDto dto,
        int? excludeId = null)
    {
        if (await repo.HasScheduleConflictAsync(
            dto.DoctorId,
            dto.DayOfWeek,
            dto.StartTime,
            dto.EndTime,
            excludeId))
        {
            return "Bác sĩ đã có ca làm việc trùng khung giờ.";
        }

        var conflicts = await roomRepo.GetRoomSchedulesAsync(
            dto.DayOfWeek,
            dto.StartTime,
            dto.EndTime,
            excludeId);

        var conflict = conflicts.FirstOrDefault(s =>
            s.ConsultationRoomId == dto.ConsultationRoomId);

        if (conflict is null)
            return null;

        var doctorName =
            conflict.Doctor?.FullName ??
            $"#{conflict.DoctorId}";

        return
            $"Phòng {RoomName(conflict)} đã được phân cho " +
            $"BS. {doctorName} ({DayLabel(conflict.DayOfWeek)}, " +
            $"{conflict.StartTime:HH:mm} - " +
            $"{conflict.EndTime:HH:mm}).";
    }

    private static string DayLabel(DayOfWeek day) =>
        day switch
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

    private async Task AddScheduleNotificationAsync(
        Doctor doctor,
        DoctorSchedule schedule,
        string title,
        string changeDescription)
    {
        if (doctor.UserId is not int doctorUserId)
            return;

        var room = RoomName(schedule) ?? "Chưa phân phòng";
        var message =
            $"{changeDescription}: {DayLabel(schedule.DayOfWeek)} · " +
            $"{schedule.StartTime:HH:mm} - " +
            $"{schedule.EndTime:HH:mm} — {room}.";

        await notificationRepo.AddDoctorScheduleNotificationAsync(
            new DoctorScheduleNotification
            {
                DoctorUserId = doctorUserId,
                DoctorScheduleId = schedule.Id,
                Title = title,
                Message = message,
                CreatedAtUtc = DateTime.UtcNow
            });

        await repo.SaveChangesAsync();
    }

    // ==================== CREATE SCHEDULE ====================

    public Task<ApiResponse<DoctorScheduleDto>>
        CreateScheduleAsync(SaveDoctorScheduleDto dto)
    {
        return WriteAsync<DoctorScheduleDto>(async () =>
        {
            if (!Enum.IsDefined(dto.DayOfWeek) ||
                dto.StartTime >= dto.EndTime)
            {
                return ApiResponse<DoctorScheduleDto>.Fail(
                    "Khung giờ làm việc không hợp lệ.", 400);
            }

            var doctor =
                await repo.GetDoctorAsync(dto.DoctorId);

            if (doctor is null || !doctor.IsActive)
            {
                return ApiResponse<DoctorScheduleDto>.Fail(
                    "Bác sĩ không tồn tại hoặc đã ngừng hoạt động.",
                    404);
            }

            var room = await roomRepo.GetByIdAsync(
                dto.ConsultationRoomId);

            if (room is null || !room.IsActive)
            {
                return ApiResponse<DoctorScheduleDto>.Fail(
                    "Phòng khám không tồn tại hoặc đã ngừng sử dụng.",
                    409);
            }

            var conflict =
                await GetScheduleConflictAsync(dto);

            if (conflict is not null)
            {
                return ApiResponse<DoctorScheduleDto>.Fail(
                    conflict, 409);
            }

            var schedule = new DoctorSchedule
            {
                DoctorId = dto.DoctorId,

                ConsultationRoomId = room.Id,

                ConsultationRoom = room,

                DayOfWeek = dto.DayOfWeek,

                StartTime = dto.StartTime,

                EndTime = dto.EndTime,

                IsActive = true
            };

            await repo.AddScheduleAsync(schedule);

            await repo.SaveChangesAsync();

            await AddScheduleNotificationAsync(
                doctor,
                schedule,
                "Bạn được phân công ca trực mới",
                "Admin vừa phân công ca trực");

            return ApiResponse<DoctorScheduleDto>.Ok(
                Map(schedule),
                "Phân công ca và phòng khám thành công.");
        });
    }

    // ==================== UPDATE SCHEDULE ====================

    public Task<ApiResponse<DoctorScheduleDto>>
        UpdateScheduleAsync(
            int id,
            SaveDoctorScheduleDto dto)
    {
        return WriteAsync<DoctorScheduleDto>(async () =>
        {
            var schedule = await repo.GetScheduleAsync(id);

            if (schedule is null)
            {
                return ApiResponse<DoctorScheduleDto>.Fail(
                    "Không tìm thấy ca làm việc.", 404);
            }

            if (!schedule.IsActive)
            {
                return ApiResponse<DoctorScheduleDto>.Fail(
                    "Ca làm việc đã ngừng hoạt động.", 409);
            }

            if (dto.DoctorId != schedule.DoctorId ||
                dto.DayOfWeek != schedule.DayOfWeek)
            {
                return ApiResponse<DoctorScheduleDto>.Fail(
                    "Không được đổi bác sĩ hoặc thứ trong tuần. " +
                    "Vui lòng tạo ca mới.",
                    400);
            }

            if (dto.StartTime >= dto.EndTime)
            {
                return ApiResponse<DoctorScheduleDto>.Fail(
                    "Khung giờ không hợp lệ.", 400);
            }

            var doctor =
                await repo.GetDoctorAsync(schedule.DoctorId);

            if (doctor is null || !doctor.IsActive)
            {
                return ApiResponse<DoctorScheduleDto>.Fail(
                    "Bác sĩ không còn hoạt động.", 409);
            }

            var room = await roomRepo.GetByIdAsync(
                dto.ConsultationRoomId);

            if (room is null || !room.IsActive)
            {
                return ApiResponse<DoctorScheduleDto>.Fail(
                    "Phòng khám không còn khả dụng.", 409);
            }

            var changed =
                schedule.StartTime != dto.StartTime ||
                schedule.EndTime != dto.EndTime ||
                schedule.ConsultationRoomId != room.Id;

            if (!changed)
            {
                return ApiResponse<DoctorScheduleDto>.Ok(
                    Map(schedule),
                    "Thông tin ca không thay đổi.");
            }

            // Không được âm thầm đổi phòng của
            // bệnh nhân đã đặt lịch.

            if (await HasBookingsForScheduleAsync(schedule))
            {
                return ApiResponse<DoctorScheduleDto>.Fail(
                    "Ca này còn lịch hẹn chưa kết thúc. " +
                    "Không thể thay đổi giờ hoặc phòng khám.",
                    409);
            }

            var conflict =
                await GetScheduleConflictAsync(dto, id);

            if (conflict is not null)
            {
                return ApiResponse<DoctorScheduleDto>.Fail(
                    conflict, 409);
            }

            schedule.StartTime = dto.StartTime;

            schedule.EndTime = dto.EndTime;

            schedule.ConsultationRoomId = room.Id;

            schedule.ConsultationRoom = room;

            await repo.SaveChangesAsync();

            await AddScheduleNotificationAsync(
                doctor,
                schedule,
                "Lịch trực của bạn vừa thay đổi",
                "Admin vừa cập nhật ca trực");

            return ApiResponse<DoctorScheduleDto>.Ok(
                Map(schedule),
                "Cập nhật ca và phòng khám thành công.");
        });
    }

    public async Task<ApiResponse<DoctorScheduleDispatchContextDto>>
        GetDispatchContextAsync(int scheduleId, DateOnly date)
    {
        var schedule = await repo.GetScheduleAsync(scheduleId);

        if (schedule is null || !schedule.IsActive)
        {
            return ApiResponse<DoctorScheduleDispatchContextDto>.Fail(
                "Không tìm thấy ca làm việc đang hoạt động.",
                404);
        }

        if (date < Today || date.DayOfWeek != schedule.DayOfWeek)
        {
            return ApiResponse<DoctorScheduleDispatchContextDto>.Fail(
                "Ngày điều phối không hợp lệ với ca làm việc.",
                400);
        }

        var startUtc = ToVietnamOffset(
            date.ToDateTime(TimeOnly.MinValue)).UtcDateTime;
        var endUtc = ToVietnamOffset(
            date.AddDays(1).ToDateTime(TimeOnly.MinValue)).UtcDateTime;
        var appointments =
            await repo.GetScheduleAppointmentsAsync(
                scheduleId,
                startUtc,
                endUtc);

        return ApiResponse<DoctorScheduleDispatchContextDto>.Ok(
            new DoctorScheduleDispatchContextDto
            {
                DoctorScheduleId = scheduleId,
                Date = date,
                BookedAppointmentCount = appointments.Count
            });
    }

    public Task<ApiResponse<DoctorScheduleDispatchResultDto>>
        DispatchScheduleAsync(
            int scheduleId,
            int actorUserId,
            DispatchDoctorScheduleRequest request)
    {
        return WriteAsync<DoctorScheduleDispatchResultDto>(async () =>
        {
            var schedule = await repo.GetScheduleAsync(scheduleId);

            if (schedule is null || !schedule.IsActive)
            {
                return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                    "Không tìm thấy ca làm việc đang hoạt động.",
                    404);
            }

            if (request.Date < Today ||
                request.Date.DayOfWeek != schedule.DayOfWeek)
            {
                return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                    "Ngày điều phối không hợp lệ với ca làm việc.",
                    400);
            }

            if (request.StartTime >= request.EndTime)
            {
                return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                    "Khung giờ điều phối không hợp lệ.",
                    400);
            }

            if (request.NoSubstitute)
            {
                var doctor = await repo.GetDoctorAsync(schedule.DoctorId);
                if (doctor is null || !doctor.IsActive)
                {
                    return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                        "Bác sĩ không tồn tại hoặc đã ngừng hoạt động.", 409);
                }

                var roomId = schedule.ConsultationRoomId ?? 0;
                if (roomId <= 0)
                {
                    return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                        "Ca làm việc chưa được phân phòng.", 409);
                }

                // Lưu override với StartTime == EndTime để khóa không cho đặt lịch mới vào ngày này
                var closedEndTime = schedule.StartTime.AddMinutes(1);
                var existingOverride = await repo.GetScheduleOverrideAsync(schedule.Id, request.Date);
                if (existingOverride is null)
                {
                    await repo.AddScheduleOverrideAsync(new DoctorScheduleOverride
                    {
                        DoctorScheduleId = schedule.Id,
                        Date = request.Date,
                        DoctorId = doctor.Id,
                        ConsultationRoomId = roomId,
                        StartTime = schedule.StartTime,
                        EndTime = closedEndTime,
                        CreatedByUserId = actorUserId,
                        CreatedAtUtc = DateTime.UtcNow
                    });
                }
                else
                {
                    existingOverride.DoctorId = doctor.Id;
                    existingOverride.ConsultationRoomId = roomId;
                    existingOverride.StartTime = schedule.StartTime;
                    existingOverride.EndTime = closedEndTime;
                }


                var dayStartUtc = ToVietnamOffset(
                    request.Date.ToDateTime(TimeOnly.MinValue)).UtcDateTime;
                var dayEndUtc = ToVietnamOffset(
                    request.Date.AddDays(1).ToDateTime(TimeOnly.MinValue)).UtcDateTime;

                var affectedAppointments = await repo.GetScheduleAppointmentsAsync(
                    schedule.Id, dayStartUtc, dayEndUtc);

                var roomDisplay = RoomName(schedule) ?? "Chưa phân phòng";

                if (request.NotifyAffectedUsers)
                {
                    await notificationRepo.AddScheduleNoSubstituteApprovedNotificationsAsync(
                        doctor.UserId,
                        schedule.Id,
                        doctor.FullName,
                        roomDisplay,
                        request.Date,
                        schedule.StartTime,
                        schedule.EndTime,
                        affectedAppointments.Count);
                }

                await repo.SaveChangesAsync();

                return ApiResponse<DoctorScheduleDispatchResultDto>.Ok(
                    new DoctorScheduleDispatchResultDto
                    {
                        DoctorScheduleId = schedule.Id,
                        Date = request.Date,
                        UpdatedAppointmentCount = affectedAppointments.Count,
                        UpdatedRecurringSchedule = false
                    },
                    "Đã duyệt cho bác sĩ nghỉ (không có người trực thay) và thông báo cho Lễ tân.");
            }



            var originalDoctor =
                await repo.GetDoctorAsync(schedule.DoctorId);
            var substituteDoctor =
                await repo.GetDoctorAsync(request.SubstituteDoctorId);

            if (originalDoctor is null || !originalDoctor.IsActive ||
                substituteDoctor is null || !substituteDoctor.IsActive)
            {
                return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                    "Bác sĩ không tồn tại hoặc đã ngừng hoạt động.",
                    409);
            }

            if (originalDoctor.Id == substituteDoctor.Id)
            {
                return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                    "Vui lòng chọn bác sĩ khác bác sĩ của ca gốc.",
                    400);
            }

            if (!string.Equals(
                    originalDoctor.Specialty,
                    substituteDoctor.Specialty,
                    StringComparison.OrdinalIgnoreCase))
            {
                return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                    "Bác sĩ thay ca phải cùng chuyên khoa.",
                    409);
            }

            var room = await roomRepo.GetByIdAsync(
                request.ConsultationRoomId);

            if (room is null || !room.IsActive)
            {
                return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                    "Phòng khám không tồn tại hoặc đã ngừng sử dụng.",
                    409);
            }

            var proposedSchedule = new SaveDoctorScheduleDto
            {
                DoctorId = substituteDoctor.Id,
                DayOfWeek = schedule.DayOfWeek,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                ConsultationRoomId = room.Id
            };
            var scheduleConflict =
                await GetScheduleConflictAsync(
                    proposedSchedule,
                    schedule.Id);

            if (scheduleConflict is not null)
            {
                return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                    scheduleConflict,
                    409);
            }

            var otherOverrides =
                await repo.GetScheduleOverridesForDateAsync(
                    request.Date);

            if (otherOverrides.Any(item =>
                    item.DoctorScheduleId != schedule.Id &&
                    item.StartTime < request.EndTime &&
                    request.StartTime < item.EndTime &&
                    (item.DoctorId == substituteDoctor.Id ||
                     item.ConsultationRoomId == room.Id)))
            {
                return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                    "Bác sĩ thay ca hoặc phòng khám đã được " +
                    "điều phối cho ca khác trong ngày này.",
                    409);
            }

            var startUtc = request.UpdateRecurringSchedule
                ? DateTime.UtcNow
                : ToVietnamOffset(
                    request.Date.ToDateTime(TimeOnly.MinValue))
                    .UtcDateTime;
            DateTime? endUtc = request.UpdateRecurringSchedule
                ? null
                : ToVietnamOffset(
                    request.Date.AddDays(1)
                        .ToDateTime(TimeOnly.MinValue))
                    .UtcDateTime;
            var appointments =
                await repo.GetScheduleAppointmentsAsync(
                    schedule.Id,
                    startUtc,
                    endUtc);
            var appointmentIds = appointments
                .Select(appointment => appointment.Id)
                .ToHashSet();

            if (appointments.Any(appointment =>
                    appointment.Status != AppointmentStatus.Booked))
            {
                return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                    "Ca có bệnh nhân đang chờ hoặc đang khám. " +
                    "Không thể điều phối tự động.",
                    409);
            }

            if (!request.UpdateRecurringSchedule)
            {
                var dispatchStartUtc = ToVietnamOffset(
                    request.Date.ToDateTime(request.StartTime))
                    .UtcDateTime;
                var dispatchEndUtc = ToVietnamOffset(
                    request.Date.ToDateTime(request.EndTime))
                    .UtcDateTime;
                var busyAppointments =
                    await repo.GetOccupiedAppointmentsAsync(
                        substituteDoctor.Id,
                        0,
                        dispatchStartUtc,
                        dispatchEndUtc,
                        roomIds: [room.Id]);

                if (busyAppointments.Any(appointment =>
                        !appointmentIds.Contains(appointment.Id)))
                {
                    return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                        "Bác sĩ thay ca hoặc phòng khám đã có " +
                        "lịch hẹn trùng trong khung giờ này.",
                        409);
                }
            }

            var substituteAppointments =
                await repo.GetDoctorAppointmentsAsync(
                    substituteDoctor.Id);
            var conflictingAppointment =
                substituteAppointments.FirstOrDefault(appointment =>
                    !appointmentIds.Contains(appointment.Id) &&
                    IsOccupied(appointment.Status) &&
                    ToVietnamTime(appointment.AppointmentDate).Date >=
                        VietnamToday &&
                    (!request.UpdateRecurringSchedule
                        ? DateOnly.FromDateTime(
                              ToVietnamTime(
                                  appointment.AppointmentDate)) ==
                          request.Date
                        : ToVietnamTime(
                              appointment.AppointmentDate).DayOfWeek ==
                          schedule.DayOfWeek) &&
                    TimeOnly.FromDateTime(
                        ToVietnamTime(
                            appointment.AppointmentDate)) <
                        request.EndTime &&
                    request.StartTime <
                    TimeOnly.FromDateTime(
                        ToVietnamTime(
                            appointment.AppointmentDate)
                            .AddMinutes(appointment.DurationMinutes)));

            if (conflictingAppointment is not null)
            {
                return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                    $"Bác sĩ thay ca đã có lịch hẹn " +
                    $"#{conflictingAppointment.Id} trùng giờ.",
                    409);
            }

            foreach (var appointment in appointments)
            {
                var appointmentStart =
                    ToVietnamTime(appointment.AppointmentDate);
                var appointmentEnd =
                    appointmentStart.AddMinutes(
                        appointment.DurationMinutes);

                if (TimeOnly.FromDateTime(appointmentStart) <
                        request.StartTime ||
                    TimeOnly.FromDateTime(appointmentEnd) >
                        request.EndTime)
                {
                    return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                        $"Lịch hẹn #{appointment.Id} nằm ngoài " +
                        "khung giờ điều phối mới.",
                        409);
                }

                if (await repo.HasAppointmentConflictAsync(
                        substituteDoctor.Id,
                        appointment.PatientId,
                        appointment.AppointmentDate,
                        appointment.AppointmentDate.AddMinutes(
                            appointment.DurationMinutes),
                        appointment.Id,
                        room.Id))
                {
                    return ApiResponse<DoctorScheduleDispatchResultDto>.Fail(
                        $"Bác sĩ thay ca hoặc phòng khám bị trùng " +
                        $"với lịch hẹn #{appointment.Id}.",
                        409);
                }
            }

            var roomName =
                ConsultationRoomService.DisplayName(room);

            if (request.UpdateRecurringSchedule)
            {
                var existingOverride =
                    await repo.GetScheduleOverrideAsync(
                        schedule.Id,
                        request.Date);

                if (existingOverride is not null)
                {
                    await repo.DeleteScheduleOverrideAsync(
                        existingOverride);
                }

                schedule.DoctorId = substituteDoctor.Id;
                // schedule.Doctor = substituteDoctor;
                schedule.StartTime = request.StartTime;
                schedule.EndTime = request.EndTime;
                schedule.ConsultationRoomId = room.Id;
                // schedule.ConsultationRoom = room;
            }
            else
            {
                var scheduleOverride =
                    await repo.GetScheduleOverrideAsync(
                        schedule.Id,
                        request.Date);

                if (scheduleOverride is null)
                {
                    await repo.AddScheduleOverrideAsync(
                        new DoctorScheduleOverride
                        {
                            DoctorScheduleId = schedule.Id,
                            Date = request.Date,
                            DoctorId = substituteDoctor.Id,
                            // Doctor = substituteDoctor,
                            ConsultationRoomId = room.Id,
                            // ConsultationRoom = room,
                            StartTime = request.StartTime,
                            EndTime = request.EndTime,
                            CreatedByUserId = actorUserId,
                            CreatedAtUtc = DateTime.UtcNow
                        });
                }
                else
                {
                    scheduleOverride.DoctorId =
                        substituteDoctor.Id;
                    // scheduleOverride.Doctor =
                    //     substituteDoctor;
                    scheduleOverride.ConsultationRoomId = room.Id;
                    // scheduleOverride.ConsultationRoom = room;
                    scheduleOverride.StartTime = request.StartTime;
                    scheduleOverride.EndTime = request.EndTime;
                }
            }

            foreach (var appointment in appointments)
            {
                appointment.DoctorId = substituteDoctor.Id;

                if (appointment.ConsultationRoomId != room.Id)
                {
                    appointment.ConsultationRoomId = room.Id;
                    appointment.ClinicRoomSnapshot = roomName;
                    appointment.RoomHistories.Add(
                        new AppointmentRoomHistory
                        {
                            Appointment = appointment,
                            DoctorScheduleId = schedule.Id,
                            ConsultationRoomId = room.Id,
                            ClinicRoomSnapshot = roomName,
                            AppointmentDateUtc =
                                appointment.AppointmentDate,
                            ChangeType =
                                AppointmentRoomChangeType.ScheduleDispatch,
                            RecordedAtUtc = DateTime.UtcNow,
                            ChangedByUserId = actorUserId
                        });
                }
            }

            if (request.NotifyAffectedUsers)
            {
                var recipients = appointments
                    .Where(appointment =>
                        appointment.Patient.UserId.HasValue)
                    .Select(appointment =>
                        new DoctorScheduleDispatchPatientRecipient(
                            appointment.Patient.UserId!.Value,
                            appointment.Id,
                            DateOnly.FromDateTime(
                                ToVietnamTime(
                                    appointment.AppointmentDate))))
                    .ToList();

                await notificationRepo
                    .AddScheduleDispatchNotificationsAsync(
                        substituteDoctor.UserId,
                        originalDoctor.UserId,
                        schedule.Id,
                        substituteDoctor.FullName,
                        originalDoctor.FullName,
                        roomName,
                        request.Date,
                        request.StartTime,
                        request.EndTime,
                        request.UpdateRecurringSchedule,
                        recipients);

            }

            await repo.SaveChangesAsync();

            return ApiResponse<DoctorScheduleDispatchResultDto>.Ok(
                new DoctorScheduleDispatchResultDto
                {
                    DoctorScheduleId = schedule.Id,
                    Date = request.Date,
                    UpdatedAppointmentCount = appointments.Count,
                    UpdatedRecurringSchedule =
                        request.UpdateRecurringSchedule
                },
                request.UpdateRecurringSchedule
                    ? "Đã cập nhật ca cố định và điều phối lịch hẹn."
                    : "Đã điều phối ca cho ngày báo bận.");
        });
    }

    // ==================== DEACTIVATE SCHEDULE ====================

    public Task<ApiResponse<bool>> DeactivateScheduleAsync(int id)
    {
        return WriteAsync<bool>(async () =>
        {
            var schedule = await repo.GetScheduleAsync(id);

            if (schedule is null)
            {
                return ApiResponse<bool>.Fail(
                    "Không tìm thấy ca làm việc.", 404);
            }

            if (!schedule.IsActive)
            {
                return ApiResponse<bool>.Ok(
                    true,
                    "Ca đã ngừng hoạt động.");
            }

            if (await HasBookingsForScheduleAsync(schedule))
            {
                return ApiResponse<bool>.Fail(
                    "Ca còn lịch hẹn chưa kết thúc.", 409);
            }

            var doctor =
                await repo.GetDoctorAsync(schedule.DoctorId);

            if (doctor is null || !doctor.IsActive)
            {
                return ApiResponse<bool>.Fail(
                    "Bác sĩ không còn hoạt động.", 409);
            }

            schedule.IsActive = false;

            await repo.SaveChangesAsync();

            await AddScheduleNotificationAsync(
                doctor,
                schedule,
                "Một ca trực đã bị hủy",
                "Admin vừa hủy ca trực");

            return ApiResponse<bool>.Ok(
                true,
                "Đã ngừng ca làm việc.");
        });
    }

    // ==================== PROTECT EXISTING BOOKINGS ====================

    private async Task<bool> HasBookingsForScheduleAsync(
        DoctorSchedule schedule)
    {
        var appointments =
            await repo.GetDoctorAppointmentsAsync(
                schedule.DoctorId);

        return appointments.Any(a =>
        {
            if (!IsOccupied(a.Status))
                return false;

            if (a.DoctorScheduleId.HasValue)
                return a.DoctorScheduleId.Value == schedule.Id;

            // Lịch hẹn cũ chưa có DoctorScheduleId.
            // Kiểm tra theo ngày và khoảng giờ thực tế.

            var localStart =
                ToVietnamTime(a.AppointmentDate);

            if (localStart.DayOfWeek != schedule.DayOfWeek)
                return false;

            var shiftStart = localStart.Date.Add(
                schedule.StartTime.ToTimeSpan());

            var shiftEnd = localStart.Date.Add(
                schedule.EndTime.ToTimeSpan());

            var localEnd =
                localStart.AddMinutes(a.DurationMinutes);

            return localStart < shiftEnd &&
                   shiftStart < localEnd;
        });
    }

    // ==================== GET ALL APPOINTMENTS ====================

    public async Task<ApiResponse<List<AppointmentDto>>>
        GetAllAsync(DateTime? from, DateTime? to)
    {
        if (from.HasValue && to.HasValue &&
            from.Value > to.Value)
        {
            return ApiResponse<List<AppointmentDto>>.Fail(
                "Khoảng ngày không hợp lệ.", 400);
        }

        var items = await repo.GetAppointmentsAsync(from, to);

        return ApiResponse<List<AppointmentDto>>.Ok(
            items.Select(Map).ToList());
    }

    public async Task<ApiResponse<List<AppointmentDto>>>
        GetMyAppointmentsAsync(int userId)
    {
        var patient = await repo.GetPatientByUserAsync(userId);

        if (patient is null)
        {
            return ApiResponse<List<AppointmentDto>>.Fail(
                "Không tìm thấy hồ sơ Patient.", 404);
        }

        var items =
            await repo.GetPatientAppointmentsAsync(patient.Id);

        return ApiResponse<List<AppointmentDto>>.Ok(
            items.Select(Map).ToList());
    }

    public async Task<ApiResponse<List<AppointmentDto>>>
        GetDoctorAppointmentsAsync(int userId)
    {
        var doctor = await repo.GetDoctorByUserAsync(userId);

        if (doctor is null)
        {
            return ApiResponse<List<AppointmentDto>>.Fail(
                "Không tìm thấy hồ sơ Doctor.", 404);
        }

        var items =
            await repo.GetDoctorAppointmentsAsync(doctor.Id);

        return ApiResponse<List<AppointmentDto>>.Ok(
            items.Select(Map).ToList());
    }

    // =====================================================
    // GENERATE SLOTS WITH ROOM INFORMATION
    // =====================================================

    private static List<FollowUpSlotDto> GenerateSlots(
        IEnumerable<DoctorSchedule> schedules,
        DateOnly date,
        int durationMinutes,
        int stepMinutes = 30)
    {
        var result = new List<FollowUpSlotDto>();

        if (durationMinutes is < 1 or > 240 ||
            stepMinutes <= 0)
        {
            return result;
        }

        var now = DateTime.UtcNow;

        foreach (var schedule in schedules.Where(s =>
            s.IsActive &&
            s.DayOfWeek == date.DayOfWeek &&
            s.StartTime < s.EndTime &&
            HasAssignedRoom(s)))
        {
            var cursor =
                date.ToDateTime(schedule.StartTime);

            var shiftEnd =
                date.ToDateTime(schedule.EndTime);

            while (cursor.AddMinutes(durationMinutes) <= shiftEnd)
            {
                var end =
                    cursor.AddMinutes(durationMinutes);

                var offset = ToVietnamOffset(cursor);

                if (offset.UtcDateTime > now)
                {
                    result.Add(new FollowUpSlotDto
                    {
                        Date = date,

                        StartTime =
                            TimeOnly.FromDateTime(cursor),

                        EndTime =
                            TimeOnly.FromDateTime(end),

                        AppointmentDate = offset,

                        DurationMinutes = durationMinutes,

                        DoctorScheduleId = schedule.Id,

                        DoctorId = schedule.DoctorId,

                        DoctorName = schedule.Doctor?.FullName ?? "",

                        ConsultationRoomId =
                            schedule.ConsultationRoomId!.Value,

                        DoctorClinicRoom =
                            RoomName(schedule)!
                    });
                }

                cursor = cursor.AddMinutes(stepMinutes);
            }
        }

        return result
            .DistinctBy(x => x.AppointmentDate)
            .OrderBy(x => x.AppointmentDate)
            .ToList();
    }

    private static DoctorSchedule ApplyScheduleOverride(
        DoctorSchedule schedule,
        DoctorScheduleOverride? scheduleOverride)
    {
        if (scheduleOverride is null)
            return schedule;

        return new DoctorSchedule
        {
            Id = schedule.Id,
            DoctorId = scheduleOverride.DoctorId,
            Doctor = scheduleOverride.Doctor,
            ConsultationRoomId =
                scheduleOverride.ConsultationRoomId,
            ConsultationRoom =
                scheduleOverride.ConsultationRoom,
            DayOfWeek = schedule.DayOfWeek,
            StartTime = scheduleOverride.StartTime,
            EndTime = scheduleOverride.EndTime,
            IsActive = schedule.IsActive
        };
    }

    // ==================== CHECK SLOT CONFLICT ====================

    private static bool IsSlotFree(
        FollowUpSlotDto slot,
        int doctorId,
        int patientId,
        IEnumerable<Appointment> occupied)
    {
        var start = slot.AppointmentDate.UtcDateTime;

        var end = start.AddMinutes(slot.DurationMinutes);

        return !occupied.Any(a =>

            (
                a.DoctorId == doctorId ||

                a.PatientId == patientId ||

                a.ConsultationRoomId == slot.ConsultationRoomId
            ) &&

            a.AppointmentDate < end &&

            start < a.AppointmentDate
                .AddMinutes(a.DurationMinutes));
    }

    private static int[] GetRoomIds(
        IEnumerable<DoctorSchedule> schedules)
    {
        return schedules
            .Where(s => s.IsActive && HasAssignedRoom(s))
            .Select(s => s.ConsultationRoomId!.Value)
            .Distinct()
            .ToArray();
    }

    private static bool MatchesExpectedRoom(
        FollowUpSlotDto slot,
        int? scheduleId,
        int? roomId)
    {
        return (!scheduleId.HasValue ||
                    scheduleId.Value == slot.DoctorScheduleId) &&

               (!roomId.HasValue ||
                    roomId.Value == slot.ConsultationRoomId);
    }

    // ==================== GET AVAILABLE SLOTS ====================

    public async Task<ApiResponse<AppointmentAvailabilityDto>>
        GetAvailableSlotsAsync(
            int doctorId,
            int actorUserId,
            bool isReceptionist,
            int? patientId,
            DateOnly? date,
            int? excludeAppointmentId = null)
    {
        Patient? patient;

        if (isReceptionist)
        {
            if (!await repo.IsActiveReceptionistAsync(actorUserId))
            {
                return ApiResponse<AppointmentAvailabilityDto>.Fail(
                    "Bạn không có quyền đặt lịch tại quầy.", 403);
            }

            if (!patientId.HasValue || patientId.Value <= 0)
            {
                return ApiResponse<AppointmentAvailabilityDto>.Fail(
                    "Vui lòng chọn bệnh nhân trước.", 400);
            }

            patient = await repo.GetPatientAsync(patientId.Value);
        }
        else
        {
            if (patientId.HasValue)
            {
                return ApiResponse<AppointmentAvailabilityDto>.Fail(
                    "Không được chỉ định bệnh nhân khác.", 403);
            }

            patient =
                await repo.GetPatientByUserAsync(actorUserId);
        }

        if (patient is null)
        {
            return ApiResponse<AppointmentAvailabilityDto>.Fail(
                "Không tìm thấy bệnh nhân hợp lệ.", 404);
        }

        if (excludeAppointmentId.HasValue)
        {
            if (excludeAppointmentId.Value <= 0)
            {
                return ApiResponse<AppointmentAvailabilityDto>.Fail(
                    "Không được phép loại trừ lịch hẹn khỏi kiểm tra.",
                    403);
            }

            var excludedAppointment =
                await repo.GetAppointmentAsync(
                    excludeAppointmentId.Value);

            var canExcludeAppointment =
                excludedAppointment is not null &&
                (isReceptionist
                    ? CanReceptionistManage(
                        excludedAppointment.Status)
                    : excludedAppointment.Status ==
                          AppointmentStatus.Booked &&
                      excludedAppointment.AppointmentDate >
                          DateTime.UtcNow);

            var canRescheduleFollowUp =
                excludedAppointment is not null &&
                (!IsFollowUp(excludedAppointment) ||
                 (isReceptionist
                     ? CanReceptionistRescheduleFollowUp(
                         excludedAppointment)
                     : CanReschedule(excludedAppointment)));

            if (excludedAppointment is null ||
                excludedAppointment.PatientId != patient.Id ||
                !canExcludeAppointment ||
                !canRescheduleFollowUp)
            {
                return ApiResponse<AppointmentAvailabilityDto>.Fail(
                    "Không tìm thấy lịch hẹn có thể đổi lịch.",
                    404);
            }
        }

        var doctor = await repo.GetDoctorAsync(doctorId);

        if (doctor is null || !doctor.IsActive)
        {
            return ApiResponse<AppointmentAvailabilityDto>.Fail(
                "Không tìm thấy bác sĩ hoạt động.", 404);
        }

        var today = Today;

        var lastDate =
            today.AddDays(BookingWindowDays - 1);

        if (date.HasValue &&
            (date.Value < today || date.Value > lastDate))
        {
            return ApiResponse<AppointmentAvailabilityDto>.Fail(
                "Chỉ được đặt lịch trong 30 ngày tới.", 400);
        }

        var fromDate = date ?? today;
        var toDate = date ?? lastDate;

        var schedules = (await repo.GetSchedulesAsync(doctorId))
            .Where(s =>
                s.IsActive &&
                s.StartTime < s.EndTime)
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .ToList();

        var overrides =
            await repo.GetScheduleOverridesAsync(
                schedules.Select(schedule => schedule.Id).ToArray(),
                fromDate,
                toDate);
        var overridesByKey = overrides.ToDictionary(
            item => (item.DoctorScheduleId, item.Date));

        var roomNames = schedules
            .Where(HasAssignedRoom)
            .Select(RoomName)
            .Concat(overrides.Select(item =>
                ConsultationRoomService.DisplayName(
                    item.ConsultationRoom)))
            .Distinct()
            .ToList();

        var result = new AppointmentAvailabilityDto
        {
            DoctorId = doctor.Id,
            DoctorName = doctor.FullName,
            DoctorSpecialty = doctor.Specialty,

            // Chỉ dùng cho Frontend cũ nếu tất cả
            // các ca có phòng đều dùng chung một tên phòng.

            DoctorClinicRoom = roomNames.Count == 1
                ? roomNames[0]
                : null,

            FromDate = fromDate,
            ToDate = toDate,

            DurationMinutes = BookingDurationMinutes,

            Schedules = schedules.Select(Map).ToList()
        };

        if (schedules.Count == 0)
        {
            return ApiResponse<AppointmentAvailabilityDto>.Ok(
                result,
                "Bác sĩ chưa có ca làm việc.");
        }

        var rangeStart = ToVietnamOffset(
            fromDate.ToDateTime(TimeOnly.MinValue))
            .UtcDateTime;

        var rangeEnd = ToVietnamOffset(
            toDate.AddDays(1)
                .ToDateTime(TimeOnly.MinValue))
            .UtcDateTime;
        var effectiveDoctorIds = overrides
            .Select(item => item.DoctorId)
            .Distinct()
            .ToArray();
        var roomIds = schedules
            .Where(HasAssignedRoom)
            .Select(schedule =>
                schedule.ConsultationRoomId!.Value)
            .Concat(overrides.Select(item =>
                item.ConsultationRoomId))
            .Distinct()
            .ToArray();

        var occupied = await repo.GetOccupiedAppointmentsAsync(
            doctorId,
            patient.Id,
            rangeStart,
            rangeEnd,
            excludeId: excludeAppointmentId,
            roomIds: roomIds,
            doctorIds: effectiveDoctorIds);

        for (var current = fromDate;
             current <= toDate;
             current = current.AddDays(1))
        {
            var currentSchedules = schedules
                .Where(schedule =>
                    schedule.DayOfWeek == current.DayOfWeek)
                .Select(schedule =>
                {
                    overridesByKey.TryGetValue(
                        (schedule.Id, current),
                        out var scheduleOverride);

                    return ApplyScheduleOverride(
                        schedule,
                        scheduleOverride);
                })
                .ToList();

            if (currentSchedules.Count == 0)
            {
                continue;
            }

            var available = GenerateSlots(
                    currentSchedules,
                    current,
                    BookingDurationMinutes,
                    BookingSlotStepMinutes)

                .Where(slot => IsSlotFree(
                    slot,
                    slot.DoctorId,
                    patient.Id,
                    occupied))

                .Select(slot => new AppointmentSlotDto
                {
                    Date = slot.Date,
                    StartTime = slot.StartTime,
                    EndTime = slot.EndTime,

                    AppointmentDate =
                        slot.AppointmentDate,

                    DoctorScheduleId =
                        slot.DoctorScheduleId,

                    ConsultationRoomId =
                        slot.ConsultationRoomId,

                    DoctorClinicRoom =
                        slot.DoctorClinicRoom,

                    DoctorId = slot.DoctorId,

                    DoctorName = slot.DoctorName,

                    IsSubstitute = slot.DoctorId != doctorId
                })
                .ToList();

            result.Dates.Add(
                new AppointmentAvailableDateDto
                {
                    Date = current,
                    DayOfWeek = current.DayOfWeek,
                    AvailableSlots = available
                });
        }

        return ApiResponse<AppointmentAvailabilityDto>.Ok(
            result,
            "Lấy danh sách giờ và phòng khám khả dụng thành công.");
    }

    public async Task<ApiResponse<AppointmentDto>>
        RescheduleBookedAppointmentAsync(
            int id,
            int actorUserId,
            bool isReceptionist,
            RescheduleBookedAppointmentDto request)
    {
        string? patientEmail = null;
        var patientName = "";
        var emailMessage = "";

        var response = await WriteAsync<AppointmentDto>(async () =>
        {
            var appointment =
                await repo.GetAppointmentAsync(id);

            if (appointment is null)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Không tìm thấy lịch hẹn có thể đổi.",
                    404);
            }

            if (isReceptionist)
            {
                if (!await repo.IsActiveReceptionistAsync(actorUserId))
                {
                    return ApiResponse<AppointmentDto>.Fail(
                        "Bạn không có quyền đổi lịch tại quầy.",
                        403);
                }

                if (!CanReceptionistManage(appointment.Status))
                {
                    return ApiResponse<AppointmentDto>.Fail(
                        "Lịch hẹn không còn ở trạng thái có thể đổi.",
                        409);
                }
            }
            else
            {
                var patient =
                    await repo.GetPatientByUserAsync(actorUserId);

                if (patient is null ||
                    patient.Id != appointment.PatientId)
                {
                    return ApiResponse<AppointmentDto>.Fail(
                        "Không được đổi lịch của người khác.",
                        403);
                }

                if (appointment.Status != AppointmentStatus.Booked ||
                    appointment.AppointmentDate <= DateTime.UtcNow)
                {
                    return ApiResponse<AppointmentDto>.Fail(
                        "Chỉ được đổi lịch đã đặt trước giờ khám.",
                        409);
                }
            }

            if (IsFollowUp(appointment) &&
                !(isReceptionist
                    ? CanReceptionistRescheduleFollowUp(appointment)
                    : CanReschedule(appointment)))
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Lịch tái khám không còn đủ điều kiện đổi.",
                    409);
            }

            if (request.AppointmentDate is null)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Vui lòng chọn giờ khám mới.",
                    400);
            }

            var startUtc =
                request.AppointmentDate.Value.UtcDateTime;
            var date = DateOnly.FromDateTime(
                ToVietnamTime(startUtc));

            if (startUtc <= DateTime.UtcNow ||
                date < Today ||
                date > Today.AddDays(BookingWindowDays - 1))
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Ngày giờ mới phải nằm trong 30 ngày tới.",
                    400);
            }

            var targetDoctor =
                await repo.GetDoctorAsync(request.DoctorId);

            if (targetDoctor is null || !targetDoctor.IsActive)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Bác sĩ được chọn không còn hoạt động.",
                    409);
            }

            if (!string.Equals(
                    appointment.Doctor?.Specialty,
                    targetDoctor.Specialty,
                    StringComparison.OrdinalIgnoreCase))
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Bác sĩ thay thế phải cùng chuyên khoa.",
                    409);
            }

            // if (IsFollowUp(appointment) &&
            //     appointment.DoctorId != targetDoctor.Id)
            // {
            //     return ApiResponse<AppointmentDto>.Fail(
            //         "Lịch tái khám phải giữ nguyên bác sĩ đã khám.",
            //         409);
            // }

            var schedule =
                await repo.GetScheduleAsync(
                    request.DoctorScheduleId);

            if (schedule is null || !schedule.IsActive)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Ca làm việc được chọn không còn hoạt động.",
                    409);
            }

            var scheduleOverride =
                await repo.GetScheduleOverrideAsync(
                    schedule.Id,
                    date);
            var effectiveSchedule =
                ApplyScheduleOverride(
                    schedule,
                    scheduleOverride);

            if (effectiveSchedule.DoctorId != targetDoctor.Id ||
                effectiveSchedule.ConsultationRoomId !=
                    request.ConsultationRoomId)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Bác sĩ hoặc phòng khám của ca đã thay đổi. " +
                    "Vui lòng tải lại giờ trống.",
                    409);
            }

            var slot = GenerateSlots(
                    [effectiveSchedule],
                    date,
                    appointment.DurationMinutes,
                    BookingSlotStepMinutes)
                .FirstOrDefault(candidate =>
                    candidate.AppointmentDate.UtcDateTime == startUtc &&
                    candidate.DoctorScheduleId ==
                        request.DoctorScheduleId &&
                    candidate.ConsultationRoomId ==
                        request.ConsultationRoomId);

            if (slot is null)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Khung giờ không thuộc ca làm việc hoặc đã qua.",
                    409);
            }

            if (appointment.AppointmentDate == startUtc &&
                appointment.DoctorId == targetDoctor.Id &&
                appointment.DoctorScheduleId ==
                    slot.DoctorScheduleId &&
                appointment.ConsultationRoomId ==
                    slot.ConsultationRoomId)
            {
                return ApiResponse<AppointmentDto>.Ok(
                    Map(appointment),
                    "Lịch hẹn không thay đổi.");
            }

            if (await repo.HasAppointmentConflictAsync(
                    targetDoctor.Id,
                    appointment.PatientId,
                    startUtc,
                    startUtc.AddMinutes(
                        appointment.DurationMinutes),
                    appointment.Id,
                    slot.ConsultationRoomId))
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Bác sĩ, bệnh nhân hoặc phòng khám đã có " +
                    "lịch trùng giờ.",
                    409);
            }

            appointment.DoctorId = targetDoctor.Id;
            if (appointment.Doctor?.Id != targetDoctor.Id)
            {
                appointment.Doctor = null!;
            }
            appointment.AppointmentDate = startUtc;
            appointment.Status = AppointmentStatus.Booked;
            appointment.CheckedInAt = null;
            appointment.CancellationReason = null;


            AssignRoom(
                appointment,
                slot,
                actorUserId,
                AppointmentRoomChangeType.Rescheduled);

            var localDateTime = ToVietnamTime(startUtc);
            var roomName = slot.DoctorClinicRoom;
            var message =
                $"Lịch hẹn #{appointment.Id} đã được đổi sang " +
                $"{localDateTime:dd/MM/yyyy 'lúc' HH:mm} với " +
                $"BS. {targetDoctor.FullName} tại {roomName}.";

            if (isReceptionist)
            {
                await notificationRepo.AddAppointmentChangeNotificationAsync(
                    appointment.Patient.UserId,
                    appointment.Id,
                    "appointment-rescheduled",
                    "Lịch hẹn của bạn đã được dời",
                    message);

                patientEmail = appointment.Patient.Email
                    ?? appointment.Patient.RecoveryEmail;
                patientName = appointment.Patient.FullName;
                emailMessage = message;
            }
            else
            {
                await notificationRepo
                    .AddReceptionistAppointmentChangeNotificationsAsync(
                        appointment.Id,
                        "appointment-rescheduled-by-patient",
                        "Bệnh nhân vừa đổi lịch hẹn",
                        $"{appointment.Patient.FullName}: {message}");
            }

            await repo.SaveChangesAsync();

            return ApiResponse<AppointmentDto>.Ok(
                Map(appointment),
                "Đã đổi lịch hẹn và thông báo cho bệnh nhân.");
        });

        if (response.Success &&
            isReceptionist &&
            !string.IsNullOrWhiteSpace(patientEmail))
        {
            await SendAppointmentChangeEmailAsync(
                patientEmail,
                patientName,
                id,
                emailMessage);
        }

        return response;
    }

    public Task<ApiResponse<int>> CloseMissedAppointmentsAsync(
        int actorUserId,
        DateOnly? date)
    {
        return WriteAsync<int>(async () =>
        {
            if (!await repo.IsActiveReceptionistAsync(actorUserId))
            {
                return ApiResponse<int>.Fail(
                    "Chỉ lễ tân được chốt lịch bỏ hẹn.",
                    403);
            }

            var targetDate = date ?? Today;
            if (targetDate != Today)
            {
                return ApiResponse<int>.Fail(
                    "Chỉ được chốt lịch bỏ hẹn trong ngày hôm nay.",
                    400);
            }

            var startUtc = ToVietnamOffset(
                    targetDate.ToDateTime(TimeOnly.MinValue))
                .UtcDateTime;
            var endOfDayUtc = ToVietnamOffset(
                    targetDate.AddDays(1)
                        .ToDateTime(TimeOnly.MinValue))
                .UtcDateTime;
            var nowUtc = DateTime.UtcNow;
            var endUtc = nowUtc < endOfDayUtc
                ? nowUtc
                : endOfDayUtc;

            if (endUtc <= startUtc)
            {
                return ApiResponse<int>.Ok(
                    0,
                    "Chưa có lịch hẹn nào đến giờ chốt bỏ hẹn.");
            }

            var candidates =
                await repo.GetMissedAppointmentCandidatesAsync(
                    startUtc,
                    endUtc);

            foreach (var appointment in candidates)
            {
                appointment.Status = AppointmentStatus.Missed;
            }

            await repo.SaveChangesAsync();

            return ApiResponse<int>.Ok(
                candidates.Count,
                $"Đã chốt {candidates.Count} lịch bỏ hẹn.");
        });
    }

    private async Task SendAppointmentChangeEmailAsync(
        string recipientEmail,
        string recipientName,
        int appointmentId,
        string message)
    {
        try
        {
            await emailService.SendAppointmentChangeNotificationAsync(
                recipientEmail,
                recipientName,
                appointmentId,
                message);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Không gửi được Email cập nhật lịch hẹn #{AppointmentId}.",
                appointmentId);
        }
    }

    // =====================================================
    // SAVE ROOM SNAPSHOT AND HISTORY
    // =====================================================

    private static void AssignRoom(
        Appointment appointment,
        FollowUpSlotDto slot,
        int actorUserId,
        AppointmentRoomChangeType changeType)
    {
        appointment.DoctorScheduleId =
            slot.DoctorScheduleId;

        appointment.ConsultationRoomId =
            slot.ConsultationRoomId;

        appointment.ClinicRoomSnapshot =
            slot.DoctorClinicRoom;

        appointment.RoomHistories.Add(
            new AppointmentRoomHistory
            {
                Appointment = appointment,

                DoctorScheduleId =
                    slot.DoctorScheduleId,

                ConsultationRoomId =
                    slot.ConsultationRoomId,

                ClinicRoomSnapshot =
                    slot.DoctorClinicRoom,

                AppointmentDateUtc =
                    slot.AppointmentDate.UtcDateTime,

                ChangeType = changeType,

                RecordedAtUtc = DateTime.UtcNow,

                ChangedByUserId = actorUserId
            });
    }

    // ==================== COUNTER BOOKING ====================

    public Task<ApiResponse<AppointmentDto>> CreateAsync(
        CreateAppointmentDto dto,
        int actorUserId)
    {
        if (!dto.AppointmentDate.HasValue)
        {
            return Task.FromResult(
                ApiResponse<AppointmentDto>.Fail(
                    "Thiếu ngày giờ khám.", 400));
        }

        return CreateInternalAsync(
            dto.PatientId,
            dto.DoctorId,
            dto.AppointmentDate.Value,
            dto.DurationMinutes,
            dto.Notes,
            dto.ServiceIds,
            AppointmentSource.AtCounter,
            actorUserId,
            dto.DoctorScheduleId,
            dto.ConsultationRoomId);
    }

    // ==================== ONLINE BOOKING ====================

    public async Task<ApiResponse<AppointmentDto>>
        BookForPatientAsync(
            int userId,
            PatientBookAppointmentDto dto)
    {
        var patient =
            await repo.GetPatientByUserAsync(userId);

        if (patient is null)
        {
            return ApiResponse<AppointmentDto>.Fail(
                "Không tìm thấy Patient hợp lệ.", 403);
        }

        if (!dto.AppointmentDate.HasValue)
        {
            return ApiResponse<AppointmentDto>.Fail(
                "Thiếu ngày giờ khám.", 400);
        }

        return await CreateInternalAsync(
            patient.Id,
            dto.DoctorId,
            dto.AppointmentDate.Value,
            dto.DurationMinutes,
            dto.Notes,
            dto.ServiceIds,
            AppointmentSource.Online,
            userId,
            dto.DoctorScheduleId,
            dto.ConsultationRoomId);
    }

    // ==================== CREATE APPOINTMENT INTERNAL ====================

    private async Task<ApiResponse<AppointmentDto>>
        CreateInternalAsync(
            int patientId,
            int doctorId,
            DateTimeOffset start,
            int duration,
            string? notes,
            List<int>? serviceIds,
            AppointmentSource source,
            int actorUserId,
            int? expectedScheduleId,
            int? expectedRoomId)
    {
        if (duration != BookingDurationMinutes)
        {
            return ApiResponse<AppointmentDto>.Fail(
                "Thời lượng phân bổ không hợp lệ.", 400);
        }

        if (notes?.Length > 500)
        {
            return ApiResponse<AppointmentDto>.Fail(
                "Ghi chú tối đa 500 ký tự.", 400);
        }

        var requestedIds = serviceIds ?? [];

        if (requestedIds.Count > 20 ||
            requestedIds.Any(id => id <= 0) ||
            requestedIds.Distinct().Count() != requestedIds.Count)
        {
            return ApiResponse<AppointmentDto>.Fail(
                "Danh sách dịch vụ không hợp lệ.", 400);
        }

        var startUtc = start.UtcDateTime;

        if (startUtc <= DateTime.UtcNow)
        {
            return ApiResponse<AppointmentDto>.Fail(
                "Không thể đặt lịch trong quá khứ.", 400);
        }

        var date = DateOnly.FromDateTime(
            ToVietnamTime(startUtc));

        if (date < Today ||
            date > Today.AddDays(BookingWindowDays - 1))
        {
            return ApiResponse<AppointmentDto>.Fail(
                "Chỉ được đặt lịch trong 30 ngày tới.", 400);
        }

        return await WriteAsync<AppointmentDto>(async () =>
        {
            if (startUtc <= DateTime.UtcNow ||
                date < Today ||
                date > Today.AddDays(BookingWindowDays - 1))
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Khung giờ không còn hợp lệ.", 409);
            }

            Patient? patient;

            if (source == AppointmentSource.Online)
            {
                patient =
                    await repo.GetPatientByUserAsync(actorUserId);
            }
            else
            {
                if (!await repo.IsActiveReceptionistAsync(
                    actorUserId))
                {
                    return ApiResponse<AppointmentDto>.Fail(
                        "Bạn không có quyền đặt lịch tại quầy.",
                        403);
                }

                patient = await repo.GetPatientAsync(patientId);
            }

            if (patient is null || patient.Id != patientId)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Không tìm thấy bệnh nhân hợp lệ.", 404);
            }

            var doctor =
                await repo.GetDoctorAsync(doctorId);

            if (doctor is null || !doctor.IsActive)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Bác sĩ không còn hoạt động.", 409);
            }

            var schedules =
                await repo.GetSchedulesAsync(doctorId);
            var overrides =
                await repo.GetScheduleOverridesAsync(
                    schedules.Select(schedule => schedule.Id).ToArray(),
                    date,
                    date);
            var overridesBySchedule = overrides
                .ToDictionary(item => item.DoctorScheduleId);
            var effectiveSchedules = schedules
                .Select(schedule =>
                {
                    overridesBySchedule.TryGetValue(
                        schedule.Id,
                        out var scheduleOverride);

                    return ApplyScheduleOverride(
                        schedule,
                        scheduleOverride);
                })
                .ToList();

            var slot = GenerateSlots(
                    effectiveSchedules,
                    date,
                    BookingDurationMinutes,
                    BookingSlotStepMinutes)

                .FirstOrDefault(x =>
                    x.AppointmentDate.UtcDateTime == startUtc &&
                    MatchesExpectedRoom(
                        x,
                        expectedScheduleId,
                        expectedRoomId));

            if (slot is null)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Ca hoặc phòng khám đã thay đổi. " +
                    "Vui lòng chọn lại giờ khám.",
                    409);
            }

            var assignedDoctor = slot.DoctorId == doctorId
                ? doctor
                : await repo.GetDoctorAsync(slot.DoctorId);

            if (assignedDoctor is null || !assignedDoctor.IsActive)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Bác sĩ thay ca không còn hoạt động.",
                    409);
            }

            if (await repo.HasAppointmentConflictAsync(
                assignedDoctor.Id,
                patientId,
                startUtc,
                startUtc.AddMinutes(duration),
                roomId: slot.ConsultationRoomId))
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Bác sĩ, bệnh nhân hoặc phòng khám " +
                    "đã có lịch trùng giờ.",
                    409);
            }

            var availableServices =
                await repo.GetBookableServicesAsync();

            var selectedServices = availableServices
                .Where(s => requestedIds.Contains(s.Id))
                .ToList();

            if (selectedServices.Count != requestedIds.Count)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Danh sách dịch vụ không hợp lệ.", 400);
            }

            var appointment = new Appointment
            {
                PatientId = patientId,

                DoctorId = assignedDoctor.Id,

                AppointmentDate = startUtc,

                DurationMinutes = BookingDurationMinutes,

                Status = AppointmentStatus.Booked,

                Source = source,

                Notes = string.IsNullOrWhiteSpace(notes)
                    ? null
                    : notes.Trim()
            };

            // Ghi phòng và lịch sử trong cùng transaction.

            AssignRoom(
                appointment,
                slot,
                actorUserId,
                AppointmentRoomChangeType.Booking);

            foreach (var service in selectedServices)
            {
                appointment.RegisteredServices.Add(
                    new AppointmentRegisteredService
                    {
                        Appointment = appointment,
                        ServiceId = service.Id,
                        RegisteredAt = DateTime.UtcNow
                    });
            }

            await repo.AddAppointmentAsync(appointment);

            await repo.SaveChangesAsync();

            if (source == AppointmentSource.Online)
            {
                var localTime = ToVietnamTime(startUtc);
                var bookingMessage =
                    $"{patient.FullName}: Lịch hẹn #{appointment.Id} vừa được đặt Online " +
                    $"vào {localTime:dd/MM/yyyy 'lúc' HH:mm} với BS. {assignedDoctor.FullName} " +
                    $"tại {slot.DoctorClinicRoom}.";

                await notificationRepo
                    .AddReceptionistAppointmentChangeNotificationsAsync(
                        appointment.Id,
                        "appointment-booked-by-patient",
                        "Bệnh nhân vừa đặt lịch khám Online",
                        bookingMessage);

                await repo.SaveChangesAsync();
            }

            var saved = await repo.GetAppointmentAsync(
                appointment.Id);


            if (saved is null)
            {
                throw new InvalidOperationException(
                    "Không đọc được lịch khám vừa tạo.");
            }

            return ApiResponse<AppointmentDto>.Ok(
                Map(saved),
                source == AppointmentSource.Online

                    ? "Đặt lịch khám Online thành công."

                    : "Đặt lịch tại quầy thành công.");
        });
    }

    // ==================== ROOM HISTORY ====================

    public async Task<ApiResponse<List<AppointmentRoomHistoryDto>>>
        GetRoomHistoryAsync(
            int id,
            int actorUserId,
            string role)
    {
        var appointment =
            await repo.GetAppointmentAsync(id);

        if (appointment is null)
        {
            return ApiResponse<List<AppointmentRoomHistoryDto>>.Fail(
                "Không tìm thấy lịch hẹn.", 404);
        }

        var allowed = role switch
        {
            "Admin" => true,

            "Receptionist" =>
                await repo.IsActiveReceptionistAsync(actorUserId),

            "Doctor" =>
                (await repo.GetDoctorByUserAsync(actorUserId))?.Id
                    == appointment.DoctorId,

            "Patient" =>
                (await repo.GetPatientByUserAsync(actorUserId))?.Id
                    == appointment.PatientId,

            _ => false
        };

        if (!allowed)
        {
            return ApiResponse<List<AppointmentRoomHistoryDto>>.Fail(
                "Bạn không có quyền xem lịch sử lịch hẹn này.",
                403);
        }

        var histories = await repo.GetRoomHistoryAsync(id);

        var result = histories.Select(x =>
            new AppointmentRoomHistoryDto
            {
                Id = x.Id,

                AppointmentId = x.AppointmentId,

                DoctorScheduleId = x.DoctorScheduleId,

                ConsultationRoomId = x.ConsultationRoomId,

                ClinicRoomSnapshot = x.ClinicRoomSnapshot,

                AppointmentDateUtc =
                    Utc(x.AppointmentDateUtc),

                RecordedAtUtc =
                    Utc(x.RecordedAtUtc),

                ChangeType = x.ChangeType,

                ChangedByUserId = role == "Patient"
                    ? null
                    : x.ChangedByUserId
            })
            .ToList();

        return ApiResponse<List<AppointmentRoomHistoryDto>>.Ok(
            result);
    }

    // ==================== FOLLOW-UP LIST ====================

    public async Task<ApiResponse<List<AppointmentDto>>>
        GetPendingFollowUpsAsync(int receptionistUserId)
    {
        if (!await repo.IsActiveReceptionistAsync(
            receptionistUserId))
        {
            return ApiResponse<List<AppointmentDto>>.Fail(
                "Bạn không có quyền quản lý tái khám.", 403);
        }

        var items = await repo.GetPendingFollowUpsAsync();

        return ApiResponse<List<AppointmentDto>>.Ok(
            items.Select(Map).ToList());
    }

    public async Task<ApiResponse<List<AppointmentDto>>>
        GetMyFollowUpsAsync(int patientUserId)
    {
        var patient =
            await repo.GetPatientByUserAsync(patientUserId);

        if (patient is null)
        {
            return ApiResponse<List<AppointmentDto>>.Fail(
                "Không tìm thấy Patient hợp lệ.", 403);
        }

        var items =
            await repo.GetPatientAppointmentsAsync(patient.Id);

        return ApiResponse<List<AppointmentDto>>.Ok(
            items.Where(IsFollowUp).Select(Map).ToList());
    }

    private async Task<bool> CanManageFollowUpAsync(
        Appointment appointment,
        int actorUserId,
        bool isReceptionist)
    {
        if (isReceptionist)
        {
            return await repo.IsActiveReceptionistAsync(
                actorUserId);
        }

        var patient =
            await repo.GetPatientByUserAsync(actorUserId);

        return patient is not null &&
               patient.Id == appointment.PatientId;
    }

    // ==================== FOLLOW-UP SLOTS ====================

    public async Task<ApiResponse<List<FollowUpSlotDto>>>
        GetFollowUpSlotsAsync(
            int id,
            int actorUserId,
            bool isReceptionist,
            DateOnly? date)
    {
        var appointment =
            await repo.GetAppointmentAsync(id);

        if (appointment is null || !IsFollowUp(appointment))
        {
            return ApiResponse<List<FollowUpSlotDto>>.Fail(
                "Không tìm thấy lịch tái khám.", 404);
        }

        if (!await CanManageFollowUpAsync(
            appointment,
            actorUserId,
            isReceptionist))
        {
            return ApiResponse<List<FollowUpSlotDto>>.Fail(
                "Bạn không có quyền truy cập lịch tái khám.", 403);
        }

        if (!CanConfirm(appointment) &&
            !CanReschedule(appointment))
        {
            return ApiResponse<List<FollowUpSlotDto>>.Fail(
                "Lịch tái khám không còn đủ điều kiện xử lý.",
                409);
        }

        var selectedDate = date ??
            (appointment.Status == AppointmentStatus.Booked

                ? DateOnly.FromDateTime(
                    ToVietnamTime(appointment.AppointmentDate))

                : appointment.FollowUpProposedDate ?? Today);

        if (selectedDate < Today ||
            selectedDate == DateOnly.MaxValue)
        {
            return ApiResponse<List<FollowUpSlotDto>>.Fail(
                "Ngày tái khám không hợp lệ.", 400);
        }

        var schedules = await repo.GetSchedulesAsync(appointment.DoctorId);

        var overrides = await repo.GetScheduleOverridesAsync(
            schedules.Select(s => s.Id).ToArray(),
            selectedDate,
            selectedDate);

        var overridesBySchedule = overrides.ToDictionary(x => x.DoctorScheduleId);

        var effectiveSchedules = schedules
            .Select(s => ApplyScheduleOverride(
                s,
                overridesBySchedule.GetValueOrDefault(s.Id)))
            .ToList();

        var slots = GenerateSlots(
            effectiveSchedules,
            selectedDate,
            appointment.DurationMinutes);


        if (slots.Count == 0)
        {
            return ApiResponse<List<FollowUpSlotDto>>.Ok(
                slots,
                "Không còn giờ khám có phòng phù hợp.");
        }

        var dayStart = ToVietnamOffset(
            selectedDate.ToDateTime(TimeOnly.MinValue))
            .UtcDateTime;

        var dayEnd = ToVietnamOffset(
            selectedDate.AddDays(1)
                .ToDateTime(TimeOnly.MinValue))
            .UtcDateTime;

        var occupied = await repo.GetOccupiedAppointmentsAsync(
            appointment.DoctorId,
            appointment.PatientId,
            dayStart,
            dayEnd,
            appointment.Id,
            GetRoomIds(schedules));

        return ApiResponse<List<FollowUpSlotDto>>.Ok(
            slots
                .Where(slot => IsSlotFree(
                    slot,
                    appointment.DoctorId,
                    appointment.PatientId,
                    occupied))
                .ToList());
    }

    // ==================== FOLLOW-UP CONFIRM ====================

    public Task<ApiResponse<AppointmentDto>>
        ConfirmFollowUpAsync(
            int id,
            int actorUserId,
            bool isReceptionist,
            ConfirmFollowUpDto dto)
    {
        return SaveFollowUpTimeAsync(
            id,
            actorUserId,
            isReceptionist,
            dto,
            false);
    }

    public Task<ApiResponse<AppointmentDto>>
        RescheduleFollowUpAsync(
            int id,
            int actorUserId,
            bool isReceptionist,
            ConfirmFollowUpDto dto)
    {
        return SaveFollowUpTimeAsync(
            id,
            actorUserId,
            isReceptionist,
            dto,
            true);
    }

    private async Task<ApiResponse<AppointmentDto>>
        SaveFollowUpTimeAsync(
            int id,
            int actorUserId,
            bool isReceptionist,
            ConfirmFollowUpDto dto,
            bool reschedule)
    {
        if (!dto.AppointmentDate.HasValue)
        {
            return ApiResponse<AppointmentDto>.Fail(
                "Vui lòng chọn giờ tái khám.", 400);
        }

        var startUtc = dto.AppointmentDate.Value.UtcDateTime;

        var date = DateOnly.FromDateTime(
            ToVietnamTime(startUtc));

        if (startUtc <= DateTime.UtcNow ||
            date == DateOnly.MaxValue)
        {
            return ApiResponse<AppointmentDto>.Fail(
                "Ngày giờ tái khám không hợp lệ.", 400);
        }

        return await WriteAsync<AppointmentDto>(async () =>
        {
            var appointment =
                await repo.GetAppointmentAsync(id);

            if (appointment is null || !IsFollowUp(appointment))
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Không tìm thấy lịch tái khám.", 404);
            }

            if (!await CanManageFollowUpAsync(
                appointment,
                actorUserId,
                isReceptionist))
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Bạn không có quyền xử lý lịch tái khám.",
                    403);
            }

            if (!(reschedule
                    ? CanReschedule(appointment)
                    : CanConfirm(appointment)))
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Lịch tái khám không còn được xử lý.", 409);
            }

            if (startUtc <= DateTime.UtcNow)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Khung giờ đã qua.", 409);
            }

            var doctor = await repo.GetDoctorAsync(
                appointment.DoctorId);

            if (doctor is null || !doctor.IsActive)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Bác sĩ không còn hoạt động.", 409);
            }

            var duration = appointment.DurationMinutes;

            if (duration is < 1 or > 240)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Thời lượng tái khám không hợp lệ.", 409);
            }

            var schedules = await repo.GetSchedulesAsync(appointment.DoctorId);

            var overrides = await repo.GetScheduleOverridesAsync(
                schedules.Select(s => s.Id).ToArray(),
                date,
                date);

            var overridesBySchedule = overrides.ToDictionary(x => x.DoctorScheduleId);

            var effectiveSchedules = schedules
                .Select(s => ApplyScheduleOverride(
                    s,
                    overridesBySchedule.GetValueOrDefault(s.Id)))
                .ToList();

            var slot = GenerateSlots(
                    effectiveSchedules,
                    date,
                    duration)
                .FirstOrDefault(x =>
                    x.AppointmentDate.UtcDateTime == startUtc &&
                    MatchesExpectedRoom(
                        x,
                        dto.DoctorScheduleId,
                        dto.ConsultationRoomId));


            if (slot is null)
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Ca hoặc phòng khám không còn phù hợp. " +
                    "Vui lòng chọn lại.",
                    409);
            }

            if (await repo.HasAppointmentConflictAsync(
                appointment.DoctorId,
                appointment.PatientId,
                startUtc,
                startUtc.AddMinutes(duration),
                appointment.Id,
                slot.ConsultationRoomId))
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Bác sĩ, bệnh nhân hoặc phòng khám đã có " +
                    "lịch trùng giờ.",
                    409);
            }

            if (reschedule &&
                appointment.AppointmentDate == startUtc &&
                appointment.DoctorScheduleId == slot.DoctorScheduleId &&
                appointment.ConsultationRoomId == slot.ConsultationRoomId &&
                !string.IsNullOrWhiteSpace(
                    appointment.ClinicRoomSnapshot))
            {
                return ApiResponse<AppointmentDto>.Ok(
                    Map(appointment),
                    "Khung giờ tái khám không thay đổi.");
            }

            appointment.AppointmentDate = startUtc;

            appointment.Status = AppointmentStatus.Booked;

            appointment.Source = AppointmentSource.FollowUp;

            appointment.FollowUpConfirmedAt = DateTime.UtcNow;

            appointment.FollowUpConfirmedByUserId = actorUserId;

            appointment.FollowUpReminderSentAt = null;

            appointment.CheckedInAt = null;

            appointment.CancellationReason = null;

            // Thêm lịch sử mới, không sửa bản ghi cũ.

            AssignRoom(
                appointment,
                slot,
                actorUserId,
                reschedule

                    ? AppointmentRoomChangeType.Rescheduled

                    : AppointmentRoomChangeType.FollowUpConfirmed);

            await repo.SaveChangesAsync();

            return ApiResponse<AppointmentDto>.Ok(
                Map(appointment),
                reschedule

                    ? "Đổi lịch tái khám thành công."

                    : "Xác nhận lịch tái khám thành công.");
        });
    }

    // ==================== CHANGE STATUS ====================

    public async Task<ApiResponse<AppointmentDto>>
        CancelFollowUpAsync(
            int id,
            int actorUserId,
            bool isReceptionist)
    {
        var response = await ChangeStatusInternalAsync(
            id,
            actorUserId,
            "cancel",
            isReceptionist,
            true);

        if (response.Success && isReceptionist)
        {
            await SendPatientAppointmentChangeEmailAsync(
                id,
                $"Lịch hẹn tái khám #{id} đã được lễ tân hủy.");
        }

        return response;
    }

    public async Task<ApiResponse<AppointmentDto>>
        ChangeStatusAsync(
            int id,
            int actorUserId,
            string operation,
            bool isStaff)
    {
        var response = await ChangeStatusInternalAsync(
            id,
            actorUserId,
            operation,
            isStaff,
            false);

        if (response.Success &&
            isStaff &&
            operation == "cancel")
        {
            await SendPatientAppointmentChangeEmailAsync(
                id,
                $"Lịch hẹn #{id} đã được lễ tân hủy.");
        }

        return response;
    }

    private async Task SendPatientAppointmentChangeEmailAsync(
        int appointmentId,
        string message)
    {
        var appointment =
            await repo.GetAppointmentAsync(appointmentId);
        var email = appointment?.Patient.Email
            ?? appointment?.Patient.RecoveryEmail;

        if (appointment is null ||
            string.IsNullOrWhiteSpace(email))
        {
            return;
        }

        await SendAppointmentChangeEmailAsync(
            email,
            appointment.Patient.FullName,
            appointmentId,
            message);
    }

    private Task<ApiResponse<AppointmentDto>>
        ChangeStatusInternalAsync(
            int id,
            int actorUserId,
            string operation,
            bool isStaff,
            bool followUpOnly)
    {
        return WriteAsync<AppointmentDto>(async () =>
        {
            var appointment =
                await repo.GetAppointmentAsync(id);

            if (appointment is null ||
                (followUpOnly && !IsFollowUp(appointment)))
            {
                return ApiResponse<AppointmentDto>.Fail(
                    "Không tìm thấy lịch hẹn.", 404);
            }

            AppointmentStatus newStatus;

            switch (operation)
            {
                case "checkin":
                    {
                        if (!isStaff ||
                            appointment.Status != AppointmentStatus.Booked)
                        {
                            return ApiResponse<AppointmentDto>.Fail(
                                "Không thể check-in lịch này.", 409);
                        }

                        if (IsFollowUp(appointment))
                        {
                            if (!await repo.IsActiveReceptionistAsync(
                                actorUserId))
                            {
                                return ApiResponse<AppointmentDto>.Fail(
                                    "Chỉ lễ tân được check-in tái khám.",
                                    403);
                            }

                            if (!appointment.FollowUpConfirmedAt.HasValue ||
                                !PreviousRecordCompleted(appointment))
                            {
                                return ApiResponse<AppointmentDto>.Fail(
                                    "Lịch tái khám chưa được xác nhận.",
                                    409);
                            }
                        }

                        if (ToVietnamTime(
                            appointment.AppointmentDate).Date
                            != VietnamToday)
                        {
                            return ApiResponse<AppointmentDto>.Fail(
                                "Chỉ được check-in vào đúng ngày khám.",
                                409);
                        }

                        appointment.CheckedInAt = DateTime.UtcNow;

                        newStatus = AppointmentStatus.Waiting;

                        break;
                    }

                case "start":
                    {
                        var doctor =
                            await repo.GetDoctorByUserAsync(actorUserId);

                        if (doctor is null ||
                            doctor.Id != appointment.DoctorId)
                        {
                            return ApiResponse<AppointmentDto>.Fail(
                                "Bạn không phải bác sĩ được phân công.",
                                403);
                        }

                        if (appointment.Status != AppointmentStatus.Waiting)
                        {
                            return ApiResponse<AppointmentDto>.Fail(
                                "Bệnh nhân chưa được check-in.", 409);
                        }

                        if (IsFollowUp(appointment) &&
                            !appointment.CheckedInAt.HasValue)
                        {
                            return ApiResponse<AppointmentDto>.Fail(
                                "Bệnh nhân chưa có thời điểm check-in.",
                                409);
                        }

                        if (ToVietnamTime(
                            appointment.AppointmentDate).Date
                            != VietnamToday)
                        {
                            return ApiResponse<AppointmentDto>.Fail(
                                "Chỉ được khám vào đúng ngày hẹn.", 409);
                        }

                        newStatus = AppointmentStatus.InProgress;

                        break;
                    }

                case "cancel":
                    {
                        if (IsFollowUp(appointment))
                        {
                            if (!await CanManageFollowUpAsync(
                                appointment,
                                actorUserId,
                                isStaff))
                            {
                                return ApiResponse<AppointmentDto>.Fail(
                                    "Bạn không có quyền hủy tái khám.",
                                    403);
                            }
                        }
                        else if (!isStaff)
                        {
                            var patient =
                                await repo.GetPatientByUserAsync(
                                    actorUserId);

                            if (patient is null ||
                                patient.Id != appointment.PatientId)
                            {
                                return ApiResponse<AppointmentDto>.Fail(
                                    "Không được hủy lịch của người khác.",
                                    403);
                            }
                        }

                        var cancellableStatus = isStaff
                            ? CanReceptionistManage(appointment.Status) ||
                              appointment.Status ==
                                  AppointmentStatus.PendingFollowUp
                            : appointment.Status ==
                                  AppointmentStatus.Booked ||
                              appointment.Status ==
                                  AppointmentStatus.PendingFollowUp;

                        if (!cancellableStatus)
                        {
                            return ApiResponse<AppointmentDto>.Fail(
                                "Lịch hẹn không còn ở trạng thái có thể hủy.",
                                409);
                        }

                        if (!isStaff &&
                            appointment.Status ==
                                AppointmentStatus.Booked &&
                            appointment.AppointmentDate <= DateTime.UtcNow)
                        {
                            return ApiResponse<AppointmentDto>.Fail(
                                "Chỉ được hủy lịch đã đặt trước giờ khám.",
                                409);
                        }

                        appointment.CancellationReason = isStaff

                            ? "Lễ tân hủy lịch."

                            : "Bệnh nhân hủy lịch.";

                        newStatus = AppointmentStatus.Cancelled;

                        var appointmentTime =
                            ToVietnamTime(appointment.AppointmentDate);
                        var cancellationMessage =
                            $"Lịch hẹn #{appointment.Id} ngày " +
                            $"{appointmentTime:dd/MM/yyyy lúc HH:mm} " +
                            (isStaff
                                ? "đã được lễ tân hủy."
                                : "đã được bệnh nhân hủy.");

                        if (isStaff)
                        {
                            await notificationRepo
                                .AddAppointmentChangeNotificationAsync(
                                    appointment.Patient.UserId,
                                    appointment.Id,
                                    "appointment-cancelled-by-receptionist",
                                    "Lịch hẹn của bạn đã bị hủy",
                                    cancellationMessage);
                        }
                        else
                        {
                            await notificationRepo
                                .AddReceptionistAppointmentChangeNotificationsAsync(
                                    appointment.Id,
                                    "appointment-cancelled-by-patient",
                                    "Bệnh nhân vừa hủy lịch hẹn",
                                    $"{appointment.Patient.FullName}: " +
                                    cancellationMessage);
                        }

                        // Không xóa thông tin phòng và lịch sử.

                        break;
                    }

                case "complete":

                    return ApiResponse<AppointmentDto>.Fail(
                        "Vui lòng hoàn thành thông qua " +
                        "MedicalRecordService.",
                        409);

                default:

                    return ApiResponse<AppointmentDto>.Fail(
                        "Thao tác không hợp lệ.", 400);
            }

            appointment.Status = newStatus;

            await repo.SaveChangesAsync();

            var message = newStatus switch
            {
                AppointmentStatus.Waiting =>
                    "Check-in thành công.",

                AppointmentStatus.InProgress =>
                    "Bắt đầu khám thành công.",

                AppointmentStatus.Cancelled =>
                    "Hủy lịch thành công.",

                _ => "Cập nhật trạng thái thành công."
            };

            return ApiResponse<AppointmentDto>.Ok(
                Map(appointment),
                message);
        });
    }

    // ==================== BOOKABLE SERVICES ====================

    public async Task<ApiResponse<List<BookableServiceDto>>>
        GetBookableServicesAsync()
    {
        var services = await repo.GetBookableServicesAsync();

        return ApiResponse<List<BookableServiceDto>>.Ok(
            services.Select(s => new BookableServiceDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                Price = s.Price
            }).ToList());
    }
}