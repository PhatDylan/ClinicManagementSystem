
using Hospital.Application.Common;

namespace Hospital.Application.LabRequests;

public interface ILabRequestService
{
    Task<ApiResponse<List<LabPackageDto>>> GetPackagesAsync(CancellationToken ct = default);

    Task<ApiResponse<LabPackageDto>> CreatePackageAsync(int adminUserId, CreateLabPackageDto dto, CancellationToken ct = default);

    Task<ApiResponse<LabPackageDto>> DisablePackageAsync(int adminUserId, int packageId, CancellationToken ct = default);

    Task<ApiResponse<LabRequestDto>> CreateRequestAsync(int doctorUserId, CreateLabRequestDto dto, CancellationToken ct = default);

    Task<ApiResponse<LabRequestDto>> GetRequestAsync(int actorUserId, int requestId, CancellationToken ct = default);

    Task<ApiResponse<List<LabRequestDto>>> GetByMedicalRecordAsync(int doctorUserId, int medicalRecordId, CancellationToken ct = default);
}
