using System.Data;

using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;

using Hospital.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class StaffProfileRepository(HospitalDbContext db) : IStaffProfileRepository
{
    // =====================================================
    // BASE USER QUERY
    // =====================================================

    private IQueryable<User> UserQuery()
    {
        return db.Users

            .Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)

            .Include(x => x.Doctor)

            .Include(x => x.StaffProfile)

            .AsSingleQuery();
    }

    // =====================================================
    // GET USER - TRACKING
    // =====================================================

    public Task<User?> GetByUserIdAsync(
        int userId,
        CancellationToken ct = default)
    {
        return UserQuery()

            .AsTracking()

            .FirstOrDefaultAsync(
                x => x.Id == userId,
                ct);
    }

    // =====================================================
    // GET USER - NO TRACKING
    // =====================================================

    public Task<User?> GetByUserIdNoTrackingAsync(
        int userId,
        CancellationToken ct = default)
    {
        return UserQuery()

            .AsNoTracking()

            .FirstOrDefaultAsync(
                x => x.Id == userId,
                ct);
    }

    // =====================================================
    // SAVE CHANGES
    // =====================================================

    public Task<int> SaveChangesAsync(
        CancellationToken ct = default)
    {
        return db.SaveChangesAsync(ct);
    }

    // =====================================================
    // TRANSACTION
    // =====================================================

    public async Task<T> InTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default)
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                ct);

        try
        {
            var result = await action(ct);

            await transaction.CommitAsync(ct);

            return result;
        }
        catch
        {
            db.ChangeTracker.Clear();

            // Transaction chưa commit sẽ được rollback
            // khi dispose.

            throw;
        }
    }
}