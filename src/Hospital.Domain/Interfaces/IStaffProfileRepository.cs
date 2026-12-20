using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;

public interface IStaffProfileRepository
{
    Task<User?> GetByUserIdAsync(int userId, CancellationToken ct = default);

    Task<User?> GetByUserIdNoTrackingAsync(int userId, CancellationToken ct = default);

    Task<int> SaveChangesAsync(CancellationToken ct = default);

    Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default);
}