using System.Data;

using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class ConsultationRoomRepository(
    HospitalDbContext db)
    : IConsultationRoomRepository
{
    public Task<List<ConsultationRoom>> GetAllAsync()
    {
        return db.Set<ConsultationRoom>()
            .AsNoTracking()
            .OrderBy(r => r.Code)
            .ToListAsync();
    }

    public Task<ConsultationRoom?> GetByIdAsync(int id)
    {
        return db.Set<ConsultationRoom>()
            .AsTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public Task<bool> CodeExistsAsync(string code)
    {
        return db.Set<ConsultationRoom>()
            .AsNoTracking()
            .AnyAsync(r => r.Code == code);
    }

    public async Task AddAsync(ConsultationRoom room)
    {
        await db.Set<ConsultationRoom>().AddAsync(room);
    }

    public Task<bool> HasActiveSchedulesAsync(int roomId)
    {
        return db.DoctorSchedules
            .AsNoTracking()
            .AnyAsync(s =>
                s.ConsultationRoomId == roomId &&
                s.IsActive);
    }

    public Task<bool> HasActiveAppointmentsAsync(int roomId)
    {
        return db.Appointments
            .AsNoTracking()
            .AnyAsync(a =>
                a.ConsultationRoomId == roomId &&
                (
                    a.Status == AppointmentStatus.Booked ||
                    a.Status == AppointmentStatus.Waiting ||
                    a.Status == AppointmentStatus.InProgress
                ));
    }

    // ==================== ROOM TIME CONFLICT ====================

    public Task<List<DoctorSchedule>> GetRoomSchedulesAsync(
        DayOfWeek day,
        TimeOnly start,
        TimeOnly end,
        int? excludeScheduleId = null)
    {
        return db.DoctorSchedules
            .AsNoTracking()
            .Include(s => s.Doctor)
            .Include(s => s.ConsultationRoom)
            .Where(s =>
                s.ConsultationRoomId.HasValue &&
                s.IsActive &&
                s.DayOfWeek == day &&
                (!excludeScheduleId.HasValue ||
                    s.Id != excludeScheduleId.Value) &&
                s.StartTime < end &&
                start < s.EndTime)
            .OrderBy(s => s.StartTime)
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