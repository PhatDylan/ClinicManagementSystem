using Hospital.Domain.Common;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public class RepositoryBase<TEntity, TKey> : IRepositoryBase<TEntity, TKey> where TEntity : BaseEntity
{
    protected readonly HospitalDbContext Db;

    public RepositoryBase(HospitalDbContext db)
    {
        Db = db;
    }

    public async Task<TEntity?> GetByIdAsync(TKey id)
    {
        return await Db.Set<TEntity>().FindAsync(id);
    }

    public async Task<IEnumerable<TEntity>> GetAllAsync()
    {
        return await Db.Set<TEntity>().AsNoTracking().ToListAsync();
    }

    public async Task AddAsync(TEntity entity)
    {
        await Db.Set<TEntity>().AddAsync(entity);
    }

    public void Update(TEntity entity)
    {
        Db.Set<TEntity>().Update(entity);
    }

    public void Remove(TEntity entity)
    {
        Db.Set<TEntity>().Remove(entity);
    }
}