using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;

public interface IAuthRepository
{
   
    Task<List<User>> GetAllAsync(CancellationToken ct = default);

    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);

    Task<User?> GetByIdNoTrackingAsync(int id, CancellationToken ct = default);

    Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default);

    Task AddAsync(User user, CancellationToken ct = default);


    Task<Role?> GetRoleByNameAsync(string roleName, CancellationToken ct = default);

    Task RemoveUserRolesAsync(int userId, CancellationToken ct = default);

    Task AddUserRoleAsync(UserRole userRole, CancellationToken ct = default);

   
    Task<Doctor?> GetDoctorByIdAsync(int doctorId, CancellationToken ct = default);

    Task<bool> HasActiveAppointmentsAsync(int doctorId, CancellationToken ct = default);

    Task<int> SaveChangesAsync(CancellationToken ct = default);

    Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default);
}