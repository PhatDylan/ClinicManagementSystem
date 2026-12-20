using Hospital.Application.Common;

namespace Hospital.Application.LabResults;

public interface ILabResultService
{

    Task<ApiResponse<LabResultDto>> CreateResultAsync(int technicianUserId, CreateLabResultDto dto, CancellationToken ct = default);

    Task<ApiResponse<LabResultDto>> UpdateResultAsync(int technicianUserId, int resultId, UpdateLabResultDto dto, CancellationToken ct = default);

    Task<ApiResponse<LabResultDto>> ConfirmResultAsync(int technicianUserId, int resultId, CancellationToken ct = default);

    Task<ApiResponse<LabResultDto>> GetResultByOrderAsync(int actorUserId, int orderId, CancellationToken ct = default);

    Task<ApiResponse<List<LabResultDto>>> GetDoctorResultsAsync(int doctorUserId, CancellationToken ct = default);

    Task<ApiResponse<List<LabResultDto>>> GetPatientResultsAsync(int patientUserId, CancellationToken ct = default);
}