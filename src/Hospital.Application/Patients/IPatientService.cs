using Hospital.Application.Common;

namespace Hospital.Application.Patients;

public interface IPatientService
{
    Task<ApiResponse<PagedResult<PatientDto>>> GetPagedAsync(string? keyword, int page, int pageSize, CancellationToken ct = default);

    Task<ApiResponse<PatientDto>> GetByIdAsync(int id, CancellationToken ct = default);

    Task<ApiResponse<PatientDto>> CreateAsync(CreatePatientDto dto, CancellationToken ct = default);

    Task<ApiResponse<PatientDto>> UpdateAsync(int id, UpdatePatientDto dto, CancellationToken ct = default);

    Task<ApiResponse<PatientDto>> RegisterAsync(PatientSignUpDto dto, CancellationToken ct = default);

    Task<ApiResponse<PatientDto>> GetMyProfileAsync(int userId, CancellationToken ct = default);

    Task<ApiResponse<PatientDto>> UpdateMyProfileAsync(int userId, UpdateMyPatientDto dto, CancellationToken ct = default);

    Task<ApiResponse<LinkedPatientAccountDto>> LinkPatientAccountAsync(int patientId, int actorUserId, LinkPatientAccountDto dto, CancellationToken ct = default);
}