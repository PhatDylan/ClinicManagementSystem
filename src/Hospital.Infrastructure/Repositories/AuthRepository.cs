using System.Data;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class AuthRepository(HospitalDbContext db) : IAuthRepository
{
  
    private IQueryable<User> UserQuery()
    {
        return db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .Include(u => u.StaffProfile)
            .Include(u => u.Doctor)
            .Include(u => u.Patient);
    }

    public Task<List<User>> GetAllAsync(CancellationToken ct = default)
    {
        return UserQuery()
            .AsNoTracking()
            .AsSplitQuery()
            .OrderBy(u => u.Id)
            .ToListAsync(ct);
    }

    public Task<User?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return UserQuery()
            .AsSplitQuery()
            .FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public Task<User?> GetByIdNoTrackingAsync(int id, CancellationToken ct = default)
    {
        return UserQuery()
            .AsNoTracking()
            .AsSplitQuery()
            .FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default)
    {
        return db.Users
            .AsNoTracking()
            .AnyAsync(u => u.Username == username, ct);
    }

  
    public async Task AddAsync(User user, CancellationToken ct = default)
    {
        await db.Users.AddAsync(user, ct);
    }

    public Task<Role?> GetRoleByNameAsync(
        string roleName,
        CancellationToken ct = default)
    {
        return db.Roles
            .AsNoTracking()
            .FirstOrDefaultAsync(
                r => r.RoleName == roleName, ct);
    }


    public async Task RemoveUserRolesAsync(int userId, CancellationToken ct = default)
    {
        var roles = await db.UserRoles
            .Where(ur => ur.UserId == userId)
            .ToListAsync(ct);

        db.UserRoles.RemoveRange(roles);
    }


    public async Task AddUserRoleAsync(UserRole userRole, CancellationToken ct = default)
    {
        await db.UserRoles.AddAsync(userRole, ct);
    }

  
    public Task<Doctor?> GetDoctorByIdAsync(int doctorId, CancellationToken ct = default)
    {
        return db.Doctors.FirstOrDefaultAsync(d => d.Id == doctorId, ct);
    }

    // Kiểm tra lịch khám đang hoạt động
    public Task<bool> HasActiveAppointmentsAsync(int doctorId, CancellationToken ct = default)
    {
        return db.Appointments
            .AsNoTracking()
            .AnyAsync(a =>
                a.DoctorId == doctorId &&
                a.Status != AppointmentStatus.Completed &&
                a.Status != AppointmentStatus.Cancelled,
                ct);
    }

 
    public Task<int> SaveChangesAsync(
        CancellationToken ct = default)
    {
        return db.SaveChangesAsync(ct);
    }

  
    public async Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var result = await action(ct);

        await transaction.CommitAsync(ct);

        return result;
    }
}