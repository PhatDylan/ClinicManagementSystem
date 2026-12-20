using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default);

    Task<bool> HasAdminAsync(CancellationToken ct = default);

    Task<Role?> GetAdminRoleAsync(CancellationToken ct = default);

    Task AddAsync(User user, CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);
}