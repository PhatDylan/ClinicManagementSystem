using Hospital.Application.Common;

namespace Hospital.Application.ServiceOrders;

public interface IServiceOrderService
{
    Task<ApiResponse<ServiceOrderDto>> CreateOrderAsync(int doctorUserId, CreateServiceOrderDto dto, CancellationToken ct = default);

    Task<ApiResponse<List<ServiceOrderDto>>> GetOrdersByMedicalRecordAsync(int doctorUserId, int medicalRecordId, CancellationToken ct = default);

    Task<ApiResponse<List<ServiceOrderDto>>> GetPendingOrdersAsync(int technicianUserId, CancellationToken ct = default);

    Task<ApiResponse<ServiceOrderDto>> CompleteNonLabAsync(int doctorUserId, int serviceOrderId, CancellationToken ct = default);

    Task<ApiResponse<ServiceOrderDto>> CancelOrderAsync(int doctorUserId, int serviceOrderId, CancellationToken ct = default);

    Task<ApiResponse<TechnicianDashboardDto>> GetTechnicianDashboardAsync(int technicianUserId, CancellationToken ct = default);

}

