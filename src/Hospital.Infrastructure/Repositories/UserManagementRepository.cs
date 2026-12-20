using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class UserManagementRepository(HospitalDbContext db) : IUserManagementRepository
{
    public async Task<List<User>> GetAllAsync(
        CancellationToken ct = default)
    {
        return await db.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .Include(u => u.Doctor)
            .Include(u => u.StaffProfile)
            .Include(u => u.Patient)
            .AsSplitQuery()
            .OrderByDescending(u => u.CreatedAt)
            .ThenByDescending(u => u.Id)
            .ToListAsync(ct);
    }

    public Task<User?> GetByIdAsync(
        int id,
        CancellationToken ct = default)
    {
        return db.Users
            .Include(u => u.Doctor)
            .Include(u => u.StaffProfile)
            .Include(u => u.Patient)
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public async Task<bool> UsernameExistsAsync(
        string username,
        CancellationToken ct = default)
    {
        return await db.Users
            .AnyAsync(u => u.Username == username, ct);
    }

    public async Task<Role?> GetRoleByNameAsync(
        string roleName,
        CancellationToken ct = default)
    {
        return await db.Roles
            .FirstOrDefaultAsync(
                r => r.RoleName == roleName, ct);
    }

    public async Task AddAsync(
        User user,
        CancellationToken ct = default)
    {
        await db.Users.AddAsync(user, ct);
    }

    public Task<Doctor?> GetDoctorForLinkAsync(
        int doctorId,
        CancellationToken ct = default)
    {
        return db.Doctors
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == doctorId, ct);
    }

    public async Task<bool> TryLinkDoctorAsync(
        int doctorId,
        int userId,
        CancellationToken ct = default)
    {
        var affectedRows = await db.Doctors
            .Where(d =>
                d.Id == doctorId &&
                d.IsActive &&
                d.UserId == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    d => d.UserId,
                    userId),
                ct);

        return affectedRows == 1;
    }

    public async Task<T> InTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default)
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.ReadCommitted,
                ct);

        try
        {
            var result = await action(ct);

            await transaction.CommitAsync(ct);

            return result;
        }
        catch
        {
            await transaction.RollbackAsync(
                CancellationToken.None);

            throw;
        }
    }

    public async Task<int> SaveChangesAsync(
        CancellationToken ct = default)
    {
        return await db.SaveChangesAsync(ct);
    }
}