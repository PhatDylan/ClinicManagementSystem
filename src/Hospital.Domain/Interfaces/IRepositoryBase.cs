using Hospital.Domain.Common;

namespace Hospital.Domain.Interfaces;

public interface IRepositoryBase<T, TKey> where T : BaseEntity
{
    Task<T?> GetByIdAsync(TKey id);
    Task<IEnumerable<T>> GetAllAsync();
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
    
}