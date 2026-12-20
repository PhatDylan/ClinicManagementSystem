using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;

public interface IUserManagementRepository
{
    Task<List<User>> GetAllAsync(CancellationToken ct = default);

    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);

    Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default);

    Task<Role?> GetRoleByNameAsync(string roleName, CancellationToken ct = default);

    Task AddAsync(User user, CancellationToken ct = default);
    
// Lấy hồ sơ bác sĩ để kiểm tra trước khi liên kết.
    Task<Doctor?> GetDoctorForLinkAsync(int doctorId, CancellationToken ct = default);

// Chỉ thành công nếu Doctor vẫn chưa có tài khoản.
    Task<bool> TryLinkDoctorAsync(int doctorId, int userId, CancellationToken ct = default);

    Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default);

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}