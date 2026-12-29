using System.Data;

using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class AppointmentRepository(
    HospitalDbContext db)
    : IAppointmentRepository
{
    // ==================== DOCTORS / PATIENTS ====================

    public Task<Doctor?> GetDoctorAsync(int id)
    {
        return db.Doctors
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id);
    }

    public Task<Patient?> GetPatientAsync(int id)
    {
        return db.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public Task<Patient?> GetPatientByUserAsync(int userId)
    {
        return db.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(p =>
                p.UserId == userId &&
                p.User != null &&
                p.User.IsActive &&
                p.User.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Patient"));
    }

    public Task<Doctor?> GetDoctorByUserAsync(int userId)
    {
        return db.Doctors
            .AsNoTracking()
            .FirstOrDefaultAsync(d =>
                d.UserId == userId &&
                d.IsActive &&
                d.User != null &&
                d.User.IsActive &&
                d.User.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Doctor"));
    }

    public Task<bool> IsActiveReceptionistAsync(int userId)
    {
        return db.Users
            .AsNoTracking()
            .AnyAsync(u =>
                u.Id == userId &&
                u.IsActive &&
                u.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Receptionist"));
    }

    // ==================== SCHEDULES ====================

    public Task<List<DoctorSchedule>> GetAllSchedulesAsync()
    {
        return db.DoctorSchedules
            .AsNoTracking()
            .Include(s => s.ConsultationRoom)
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .ToListAsync();
    }

    public Task<DoctorSchedule?> GetScheduleAsync(int id)
    {
        return db.DoctorSchedules
            .AsTracking()
            .Include(s => s.ConsultationRoom)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public Task<List<DoctorSchedule>> GetSchedulesAsync(
        int doctorId)
    {
        return db.DoctorSchedules
            .AsNoTracking()
            .Include(s => s.ConsultationRoom)
            .Include(s => s.Doctor)
            .Where(s => s.DoctorId == doctorId)
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .ToListAsync();
    }

    public Task<DoctorScheduleOverride?> GetScheduleOverrideAsync(
        int scheduleId,
        DateOnly date)
    {
        return db.DoctorScheduleOverrides
            .AsTracking()
            .Include(item => item.Doctor)
            .Include(item => item.ConsultationRoom)
            .FirstOrDefaultAsync(item =>
                item.DoctorScheduleId == scheduleId &&
                item.Date == date);
    }

    public Task DeleteScheduleOverrideAsync(
        DoctorScheduleOverride scheduleOverride)
    {
        db.DoctorScheduleOverrides.Remove(scheduleOverride);
        return Task.CompletedTask;
    }

    public Task<List<DoctorScheduleOverride>>
        GetScheduleOverridesAsync(
            int[] scheduleIds,
            DateOnly fromDate,
            DateOnly toDate)
    {
        if (scheduleIds.Length == 0)
        {
            return Task.FromResult(
                new List<DoctorScheduleOverride>());
        }

        return db.DoctorScheduleOverrides
            .AsNoTracking()
            .Include(item => item.Doctor)
            .Include(item => item.ConsultationRoom)
            .Where(item =>
                scheduleIds.Contains(item.DoctorScheduleId) &&
                item.Date >= fromDate &&
                item.Date <= toDate)
            .ToListAsync();
    }

    public Task<List<DoctorScheduleOverride>>
        GetScheduleOverridesForDateAsync(DateOnly date)
    {
        return db.DoctorScheduleOverrides
            .AsNoTracking()
            .Where(item =>
                item.Date == date &&
                item.StartTime < item.EndTime)
            .ToListAsync();
    }


    public Task<List<Appointment>> GetScheduleAppointmentsAsync(
        int scheduleId,
        DateTime fromUtc,
        DateTime? toUtc)
    {
        var query = db.Appointments
            .AsTracking()
            .Include(item => item.Patient)
            .Where(item =>
                item.DoctorScheduleId == scheduleId &&
                (item.Status == AppointmentStatus.Booked ||
                 item.Status == AppointmentStatus.Waiting ||
                 item.Status == AppointmentStatus.InProgress) &&
                item.AppointmentDate >= fromUtc);

        if (toUtc.HasValue)
        {
            query = query.Where(item =>
                item.AppointmentDate < toUtc.Value);
        }

        return query
            .OrderBy(item => item.AppointmentDate)
            .ToListAsync();
    }

    public Task<List<DoctorScheduleOverride>> GetDoctorSubstituteOverridesAsync(
    int doctorId,
    DateOnly fromDate)
    {
        return db.DoctorScheduleOverrides
            .AsNoTracking()
            .Include(o => o.DoctorSchedule)
            .Include(o => o.ConsultationRoom)
            .Where(o =>
                o.DoctorId == doctorId &&
                o.Date >= fromDate &&
                o.StartTime < o.EndTime &&
                o.DoctorSchedule.IsActive &&
                o.DoctorSchedule.DoctorId != doctorId)
            .OrderBy(o => o.Date)
            .ThenBy(o => o.StartTime)
            .ToListAsync();
    }


    // ==================== APPOINTMENT QUERY ====================

    private IQueryable<Appointment> AppointmentQuery(
        bool tracking = false)
    {
        IQueryable<Appointment> query = tracking

            ? db.Appointments.AsTracking()

            : db.Appointments.AsNoTracking();

        return query
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .Include(a => a.MedicalRecord)
            .Include(a => a.PreviousMedicalRecord!)
                .ThenInclude(r => r.Appointment)
            .Include(a => a.RegisteredServices)
                .ThenInclude(r => r.Service)
            .AsSplitQuery();
    }

    public Task<List<Appointment>> GetAppointmentsAsync(
        DateTime? from,
        DateTime? to)
    {
        var query = AppointmentQuery();

        if (from.HasValue)
        {
            query = query.Where(a =>
                a.AppointmentDate >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(a =>
                a.AppointmentDate <= to.Value);
        }

        return query
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync();
    }

    public Task<List<Appointment>> GetPatientAppointmentsAsync(
        int patientId)
    {
        return AppointmentQuery()
            .Where(a => a.PatientId == patientId)
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync();
    }

    public Task<List<Appointment>> GetDoctorAppointmentsAsync(
        int doctorId)
    {
        return AppointmentQuery()
            .Where(a => a.DoctorId == doctorId)
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync();
    }

    public Task<Appointment?> GetAppointmentAsync(int id)
    {
        return AppointmentQuery(tracking: true)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public Task<List<Appointment>> GetMissedAppointmentCandidatesAsync(
        DateTime startUtc,
        DateTime endUtc)
    {
        return db.Appointments
            .AsTracking()
            .Where(appointment =>
                appointment.Status == AppointmentStatus.Booked &&
                !appointment.CheckedInAt.HasValue &&
                appointment.AppointmentDate >= startUtc &&
                appointment.AppointmentDate < endUtc)
            .OrderBy(appointment => appointment.AppointmentDate)
            .ToListAsync();
    }

    // ==================== ROOM HISTORY ====================

    public Task<List<AppointmentRoomHistory>> GetRoomHistoryAsync(
        int appointmentId)
    {
        return db.Set<AppointmentRoomHistory>()
            .AsNoTracking()
            .Where(x => x.AppointmentId == appointmentId)
            .OrderBy(x => x.RecordedAtUtc)
            .ThenBy(x => x.Id)
            .ToListAsync();
    }

    // ==================== FOLLOW-UP ====================

    public Task<List<Appointment>> GetPendingFollowUpsAsync()
    {
        return AppointmentQuery()
            .Where(a =>
                a.PreviousMedicalRecordId.HasValue &&
                a.Status == AppointmentStatus.PendingFollowUp)
            .OrderBy(a => a.FollowUpProposedDate)
            .ThenByDescending(a => a.FollowUpRequestedAt)
            .ToListAsync();
    }

    // ==================== OCCUPIED TIME ====================

    private IQueryable<Appointment> OccupiedQuery(
        int doctorId,
        int patientId,
        DateTime startUtc,
        DateTime endUtc,
        int? excludeId,
        int[]? roomIds,
        int[]? doctorIds)
    {
        var rooms = roomIds ?? [];
        var doctors = doctorIds ?? [];

        return db.Appointments
            .AsNoTracking()
            .Where(a =>

                (!excludeId.HasValue ||
                    a.Id != excludeId.Value) &&

                (
                    a.Status == AppointmentStatus.Booked ||
                    a.Status == AppointmentStatus.Waiting ||
                    a.Status == AppointmentStatus.InProgress
                ) &&

                (
                    a.DoctorId == doctorId ||
                    doctors.Contains(a.DoctorId) ||

                    a.PatientId == patientId ||

                    (
                        a.ConsultationRoomId.HasValue &&

                        rooms.Contains(
                            a.ConsultationRoomId.Value)
                    )
                ) &&

                a.AppointmentDate < endUtc &&

                startUtc < a.AppointmentDate
                    .AddMinutes(a.DurationMinutes));
    }

    public Task<List<Appointment>> GetOccupiedAppointmentsAsync(
        int doctorId,
        int patientId,
        DateTime startUtc,
        DateTime endUtc,
        int? excludeId = null,
        int[]? roomIds = null,
        int[]? doctorIds = null)
    {
        return OccupiedQuery(
                doctorId,
                patientId,
                startUtc,
                endUtc,
                excludeId,
                roomIds,
                doctorIds)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync();
    }

    // ==================== SCHEDULE CONFLICT ====================

    public Task<bool> HasScheduleConflictAsync(
        int doctorId,
        DayOfWeek day,
        TimeOnly start,
        TimeOnly end,
        int? excludeId = null)
    {
        return db.DoctorSchedules.AnyAsync(s =>
            s.DoctorId == doctorId &&
            s.DayOfWeek == day &&
            s.IsActive &&
            (!excludeId.HasValue ||
                s.Id != excludeId.Value) &&
            s.StartTime < end &&
            start < s.EndTime);
    }

    public Task<bool> IsDoctorAvailableAsync(
        int doctorId,
        DayOfWeek day,
        TimeOnly start,
        TimeOnly end)
    {
        return db.DoctorSchedules.AnyAsync(s =>
            s.DoctorId == doctorId &&
            s.DayOfWeek == day &&
            s.IsActive &&
            s.ConsultationRoom != null &&
            s.ConsultationRoom.IsActive &&
            s.StartTime <= start &&
            s.EndTime >= end);
    }

    // ==================== APPOINTMENT CONFLICT ====================

    public Task<bool> HasAppointmentConflictAsync(
        int doctorId,
        int patientId,
        DateTime startUtc,
        DateTime endUtc,
        int? excludeId = null,
        int? roomId = null)
    {
        return OccupiedQuery(
                doctorId,
                patientId,
                startUtc,
                endUtc,
                excludeId,
                roomId.HasValue
                    ? new[] { roomId.Value }
                    : null,
                null)
            .AnyAsync();
    }

    // ==================== CREATE ====================

    public async Task AddScheduleAsync(DoctorSchedule schedule)
    {
        await db.DoctorSchedules.AddAsync(schedule);
    }

    public async Task AddScheduleOverrideAsync(
        DoctorScheduleOverride scheduleOverride)
    {
        await db.DoctorScheduleOverrides.AddAsync(
            scheduleOverride);
    }

    public async Task AddAppointmentAsync(Appointment appointment)
    {
        await db.Appointments.AddAsync(appointment);
    }

    // ==================== SERVICES ====================

    public Task<List<Service>> GetBookableServicesAsync()
    {
        return db.Services
            .AsNoTracking()
            .Where(s =>
                s.IsActive &&
                !s.RequiresLabResult &&
                (
                    s.Category == ServiceCategory.Consultation ||
                    s.Category == ServiceCategory.Procedure
                ))
            .OrderBy(s => s.Name)
            .ToListAsync();
    }

    public async Task SaveChangesAsync()
    {
        await db.SaveChangesAsync();
    }

    // ==================== TRANSACTION ====================

    public async Task<T> InTransactionAsync<T>(
        Func<Task<T>> action)
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        try
        {
            var result = await action();

            await transaction.CommitAsync();

            return result;
        }
        catch (Exception ex)
        {
            try
            {
                await transaction.RollbackAsync(
                    CancellationToken.None);
            }
            catch
            {
                // SQL Server có thể đã rollback do deadlock.
            }

            db.ChangeTracker.Clear();

            if (IsConcurrencyConflict(ex))
            {
                throw new AppointmentBookingConflictException(ex);
            }

            throw;
        }
    }

    private static bool IsConcurrencyConflict(Exception ex)
    {
        if (ex is DbUpdateConcurrencyException)
            return true;

        for (Exception? current = ex;
             current is not null;
             current = current.InnerException)
        {
            if (current is SqlException sqlException &&
                sqlException.Number is 1205 or 2601 or 2627)
            {
                return true;
            }
        }

        return false;
    }
}