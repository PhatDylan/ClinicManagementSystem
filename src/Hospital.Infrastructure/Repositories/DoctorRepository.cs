using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class DoctorRepository(
    HospitalDbContext db) : IDoctorRepository
{
    // ==================== GET ALL ====================

    public Task<List<Doctor>> GetAllAsync(
        CancellationToken ct = default)
    {
        return db.Doctors

            .AsNoTracking()

            .OrderBy(d => d.FullName)

            .ToListAsync(ct);
    }

    // ==================== GET BY ID ====================

    public Task<Doctor?> GetByIdAsync(
        int id,
        CancellationToken ct = default)
    {
        // Cần tracking để Update và Deactivate
        // được lưu khi gọi SaveChangesAsync.

        return db.Doctors

            .AsTracking()

            .FirstOrDefaultAsync(
                d => d.Id == id,
                ct);
    }

    // ==================== GET DOCTOR BY USER ====================

    public Task<Doctor?> GetByUserIdAsync(
        int userId,
        CancellationToken ct = default)
    {
        return db.Doctors

            .AsNoTracking()

            .FirstOrDefaultAsync(d =>

                d.UserId == userId &&

                d.User != null &&

                d.User.IsActive &&

                d.User.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Doctor"),

                ct);
    }

    // ==================== ADD ====================

    public async Task AddAsync(
        Doctor doctor,
        CancellationToken ct = default)
    {
        await db.Doctors.AddAsync(
            doctor,
            ct);
    }

    // ==================== CHECK APPOINTMENTS ====================

    public Task<bool> HasActiveAppointmentsAsync(
        int doctorId,
        CancellationToken ct = default)
    {
        return db.Appointments

            .AsNoTracking()

            .AnyAsync(a =>

                a.DoctorId == doctorId &&

                a.Status != AppointmentStatus.Completed &&

                a.Status != AppointmentStatus.Cancelled,

                ct);
    }

    // ==================== SAVE ====================

    public async Task SaveChangesAsync(
        CancellationToken ct = default)
    {
        await db.SaveChangesAsync(ct);
    }
}