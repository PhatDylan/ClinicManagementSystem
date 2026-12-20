using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;

public interface IMedicalRecordRepository
{
    Task<Appointment?> GetAppointmentAsync(int appointmentId, CancellationToken ct = default);

    Task<MedicalRecord?> GetByIdAsync(int id, CancellationToken ct = default);

    Task<MedicalRecord?> GetByAppointmentIdAsync(int appointmentId, CancellationToken ct = default);

    Task<List<MedicalRecord>> GetDoctorRecordsAsync(int userId, CancellationToken ct = default);

    Task<List<MedicalRecord>> GetPatientRecordsAsync(int userId, CancellationToken ct = default);

    // ==================== AUTHORIZATION ====================

    Task<bool> IsAssignedDoctorAsync(int userId, int appointmentId, CancellationToken ct = default);

    Task<bool> IsPatientOwnerAsync(int userId, int appointmentId, CancellationToken ct = default);

    // ==================== VALIDATION ====================

    Task<bool> HasActiveLabOrdersAsync(int medicalRecordId, CancellationToken ct = default);

    Task<bool> HasPendingLabOrdersAsync(int medicalRecordId, CancellationToken ct = default);

    Task<bool> HasUnconfirmedPrescriptionAsync(int medicalRecordId, CancellationToken ct = default);

    Task<bool> HasPendingServiceOrdersAsync(int medicalRecordId, CancellationToken ct = default);

    // ==================== CREATE / SAVE ====================

    Task AddAsync(MedicalRecord record, CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);

    Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default);
    
}