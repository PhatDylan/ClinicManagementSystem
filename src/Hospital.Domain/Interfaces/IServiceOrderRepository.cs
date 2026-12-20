
using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;


public interface IServiceOrderRepository
{
    Task<MedicalRecord?> GetMedicalRecordAsync(int id, CancellationToken ct = default);
    Task<Service?> GetServiceAsync(int id, CancellationToken ct = default);
    Task<ServiceOrder?> GetOrderAsync(int id, CancellationToken ct = default);
    Task<List<ServiceOrder>> GetOrdersByRecordAsync(int medicalRecordId, CancellationToken ct = default);
    Task<List<ServiceOrder>> GetPendingLabOrdersAsync(int technicianUserId, CancellationToken ct = default);
    Task AddOrderAsync(ServiceOrder order, CancellationToken ct = default);
    Task<bool> IsAssignedDoctorAsync(int actorUserId, int medicalRecordId, CancellationToken ct = default);
    Task<bool> IsActiveTechnicianAsync(int userId, CancellationToken ct = default);

    // Chặn chỉ định cùng dịch vụ nhiều lần trong một hồ sơ khám đang hoạt động.
    Task<bool> HasActiveOrderAsync(int medicalRecordId, int serviceId, CancellationToken ct = default);


    // Lấy các xét nghiệm tạo hôm nay và công việc còn chờ.
    Task<List<ServiceOrder>> GetDashboardLabOrdersAsync(DateTime fromUtc, DateTime toUtc, int technicianUserId, CancellationToken ct = default);

    // Đếm số kết quả được xác nhận trong ngày.
    Task<int> CountConfirmedResultsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);
    Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default);

}