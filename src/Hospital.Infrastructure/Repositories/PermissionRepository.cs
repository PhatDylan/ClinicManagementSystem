using System.Data;
using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class PermissionRepository(HospitalDbContext db) : IPermissionRepository
{
    public async Task<List<Role>> GetRolesAsync(CancellationToken ct = default)
    {
        return await db.Roles.AsNoTracking()
            .OrderBy(x => x.Id)
            .ToListAsync(ct);
    }

    public async Task<List<Permission>> GetPermissionsAsync(CancellationToken ct = default)
    {
        return await db.Permissions.AsNoTracking()
            .OrderBy(x => x.Id)
            .ToListAsync(ct);
    }

    public async Task<Role?> GetRoleWithPermissionsAsync(int roleId, CancellationToken ct = default)
    {
        return await db.Roles.AsNoTracking()
            .Include(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .SingleOrDefaultAsync(r => r.Id == roleId, ct);
    }

    public async Task<User?> GetUserWithRolesAsync(int userId, CancellationToken ct = default)
    {
        return await db.Users
            .AsNoTracking()
            .Include(u => u.StaffProfile)
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .SingleOrDefaultAsync(u => u.Id == userId, ct);
    }
    public async Task<bool> HasPermissionAsync(int userId, string permission, CancellationToken ct = default)
    {
        return await db.Users.AsNoTracking()
            .AnyAsync(u =>
                u.Id == userId &&
                u.IsActive &&
                u.UserRoles.Any(ur =>
                    ur.Role.RolePermissions.Any(rp =>
                        rp.Permission.PermissionName == permission
                    )
                ), ct);
    }

    public async Task<bool> HasOtherActiveAdminAsync(int userId, CancellationToken ct = default)
    {
        return await db.Users.AsNoTracking()
            .AnyAsync(u =>
                u.Id != userId &&
                u.IsActive &&
                u.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Admin"), ct);
    }

    public async Task<List<Role>> GetRolesByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
    {
        return await db.Roles.AsNoTracking()
            .Where(r => ids.Contains(r.Id))
            .ToListAsync(ct);
    }

    public async Task<List<Permission>> GetPermissionsByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default)
    {
        return await db.Permissions.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToListAsync(ct);
    }

    public async Task ReplaceRolePermissionsAsync(int roleId, IReadOnlyCollection<int> permissionIds, CancellationToken ct = default)
    {
        var oldItems = await db.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .ToListAsync(ct);

        db.RolePermissions.RemoveRange(oldItems);


        await db.SaveChangesAsync(ct);

        var newItems = permissionIds.Select(id =>
            new RolePermission
            {
                RoleId = roleId,
                PermissionId = id
            });

        await db.RolePermissions.AddRangeAsync(newItems, ct);
    }

    public async Task ReplaceUserRolesAsync(int userId, IReadOnlyCollection<int> roleIds, CancellationToken ct = default)
    {
        var oldItems = await db.UserRoles
            .Where(ur => ur.UserId == userId)
            .ToListAsync(ct);

        db.UserRoles.RemoveRange(oldItems);

        await db.SaveChangesAsync(ct);

        var newItems = roleIds.Select(id =>
            new UserRole
            {
                UserId = userId,
                RoleId = id
            });

        await db.UserRoles.AddRangeAsync(
            newItems, ct);
    }

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken ct = default)
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);

        await action(ct);

        await transaction.CommitAsync(ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        await db.SaveChangesAsync(ct);
    }
}