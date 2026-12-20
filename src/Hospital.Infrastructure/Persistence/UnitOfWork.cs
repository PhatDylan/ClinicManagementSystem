using Hospital.Domain.Interfaces;

namespace Hospital.Infrastructure.Persistence;

public sealed class UnitOfWork(HospitalDbContext db) : IUnitOfWork
{
    public async Task<int> SaveChangeAsync(CancellationToken cancellationToken = default)
    {
        return await db.SaveChangesAsync(cancellationToken);
    }
}