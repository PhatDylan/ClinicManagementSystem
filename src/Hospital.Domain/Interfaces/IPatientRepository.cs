using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;

public interface IPatientRepository
{
    Task<(List<Patient> Items, int Total)> GetPagedAsync(string? keyword, int page, int pageSize, CancellationToken ct = default);

    Task<Patient?> GetByIdAsync(int id, CancellationToken ct = default);

    Task<Patient?> GetByUserIdAsync(int userId, CancellationToken ct = default);

    Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default);

    Task<bool> PatientExistsAsync(string fullName, DateTime dateOfBirth, string phone, CancellationToken ct = default);

    Task<Role?> GetPatientRoleAsync(CancellationToken ct = default);

    Task AddAsync(Patient patient, CancellationToken ct = default);

    Task AddUserAsync(User user, CancellationToken ct = default);

    Task<Patient?> GetPatientForLinkAsync(int patientId, CancellationToken ct = default);

    Task<bool> CanLinkPatientAccountAsync(int actorUserId, CancellationToken ct = default);

    Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default);

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}