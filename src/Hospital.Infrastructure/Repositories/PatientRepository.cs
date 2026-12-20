using System.Data;
using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class PatientRepository(HospitalDbContext db) : IPatientRepository
{
    public async Task<(List<Patient> Items, int Total)> GetPagedAsync(string? keyword, int page, int pageSize, CancellationToken ct = default)
    {
        var query = db.Patients.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var search = keyword.Trim();

            query = query.Where(p => p.FullName.Contains(search) || (p.Phone != null && p.Phone.Contains(search)));
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<Patient?> GetByIdAsync(int id,CancellationToken ct = default)
    {
        return await db.Patients.FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<Patient?> GetByUserIdAsync(int userId, CancellationToken ct = default)
    {
        return await db.Patients.FirstOrDefaultAsync(p => p.UserId == userId && p.User != null && p.User.IsActive &&
        p.User.UserRoles.Any(ur => ur.Role.RoleName == "Patient"), ct);
    }

    public async Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default)
    {
        return await db.Users.AnyAsync(u => u.Username == username, ct);
    }

    public async Task<bool> PatientExistsAsync(string fullName, DateTime dateOfBirth, string phone, CancellationToken ct = default)
    {
        return await db.Patients.AsNoTracking().AnyAsync(p =>
                p.FullName == fullName &&
                p.DateOfBirth == dateOfBirth &&
                p.Phone == phone, ct);
    }

    public async Task<Role?> GetPatientRoleAsync(CancellationToken ct = default)
    {
        return await db.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.RoleName == "Patient", ct);
    }

    public async Task AddAsync(Patient patient, CancellationToken ct = default)
    {
        await db.Patients.AddAsync(patient, ct);
    }

    public async Task AddUserAsync(User user, CancellationToken ct = default)
    {
        await db.Users.AddAsync(user, ct);
    }

    public async Task<Patient?> GetPatientForLinkAsync(int patientId, CancellationToken ct = default)
    {
        return await db.Patients.FirstOrDefaultAsync(p => p.Id == patientId, ct);
    }

    public async Task<bool> CanLinkPatientAccountAsync(int actorUserId, CancellationToken ct = default)
    {
        return await db.Users.AsNoTracking().AnyAsync(u =>
            u.Id == actorUserId &&
            u.IsActive &&
            u.UserRoles.Any(ur =>
                ur.Role.RoleName == "Admin" ||
                ur.Role.RoleName == "Receptionist"), ct);
    }

    public async Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default)
    {
        await using var transaction =
        await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, ct);

    var result = await action(ct);

    await transaction.CommitAsync(ct);

    return result;
}

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        return await db.SaveChangesAsync(ct);
    }
}