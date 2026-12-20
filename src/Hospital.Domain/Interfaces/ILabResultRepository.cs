using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;

public interface ILabResultRepository
{
    Task<MedicalRecord?> GetMedicalRecordAsync(int id, CancellationToken ct = default);

    Task<Service?> GetServiceAsync(int id, CancellationToken ct = default);

    Task<ServiceOrder?> GetOrderAsync(int id, CancellationToken ct = default);

    Task<LabResult?> GetResultAsync(int id, CancellationToken ct = default);

    Task<LabResult?> GetResultByOrderAsync(int orderId, CancellationToken ct = default);

    Task<List<LabResult>> GetDoctorResultsAsync(int doctorUserId, CancellationToken ct = default);

    Task<List<LabResult>> GetPatientResultsAsync(int patientUserId, CancellationToken ct = default);

    Task<bool> IsAssignedDoctorAsync(int actorUserId, int medicalRecordId, CancellationToken ct = default);

    Task<bool> IsActiveTechnicianAsync(int userId, CancellationToken ct = default);

    Task AddResultAsync(LabResult result, CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);

    Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default);
}