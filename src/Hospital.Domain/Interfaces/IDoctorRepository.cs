using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;

public interface IDoctorRepository
{
    Task<List<Doctor>> GetAllAsync(
        CancellationToken ct = default);

    Task<Doctor?> GetByIdAsync(
        int id,
        CancellationToken ct = default);

    Task<Doctor?> GetByUserIdAsync(
        int userId,
        CancellationToken ct = default);

    Task AddAsync(
        Doctor doctor,
        CancellationToken ct = default);

    Task<bool> HasActiveAppointmentsAsync(
        int doctorId,
        CancellationToken ct = default);

    Task SaveChangesAsync(
        CancellationToken ct = default);
}