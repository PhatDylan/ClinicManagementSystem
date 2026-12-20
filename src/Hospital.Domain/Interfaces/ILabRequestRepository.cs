
using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;

public interface ILabRequestRepository
{
    Task<bool> IsActiveAdminAsync(int userId, CancellationToken ct = default);

    Task<bool> IsActiveTechnicianAsync(int userId, CancellationToken ct = default);

    Task<bool> IsAssignedDoctorAsync(int userId, int medicalRecordId, CancellationToken ct = default);

    Task<List<LabPackage>> GetActivePackagesAsync(CancellationToken ct = default);

    Task<LabPackage?> GetPackageAsync(int packageId, CancellationToken ct = default);

    Task<bool> PackageNameExistsAsync(string name, CancellationToken ct = default);

    Task AddPackageAsync(LabPackage package, CancellationToken ct = default);

    Task<MedicalRecord?> GetMedicalRecordAsync(int medicalRecordId, CancellationToken ct = default);

    Task<List<Service>> GetServicesAsync(IEnumerable<int> serviceIds, CancellationToken ct = default);

    Task<bool> HasActiveOrdersAsync(int medicalRecordId, IEnumerable<int> serviceIds, CancellationToken ct = default);

    Task AddRequestAsync(LabRequest request, CancellationToken ct = default);

    Task<LabRequest?> GetRequestByIdAsync(int requestId, CancellationToken ct = default);

    Task<LabRequest?> GetRequestByKeyAsync(Guid requestKey, CancellationToken ct = default);

    Task<List<LabRequest>> GetRequestsByRecordAsync(int medicalRecordId, CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);

    Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default);
}
