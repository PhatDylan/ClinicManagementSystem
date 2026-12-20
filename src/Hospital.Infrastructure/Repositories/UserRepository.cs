using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class UserRepository(HospitalDbContext db) : IUserRepository
{
    public async Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        return await db.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .ThenInclude(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Username == username, ct);
    }

    public async Task<bool> HasAdminAsync(CancellationToken ct = default)
    {
        return await db.Users.AnyAsync(u => u.UserRoles.Any(ur => ur.Role.RoleName == "Admin"), ct);
    }

    public async Task<Role?> GetAdminRoleAsync(CancellationToken ct = default)
    {
        return await db.Roles.SingleOrDefaultAsync(r => r.RoleName == "Admin", ct);
    }

    public async Task AddAsync(User user, CancellationToken ct = default)
    {
        await db.Users.AddAsync(user, ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        await db.SaveChangesAsync(ct);
    }
}