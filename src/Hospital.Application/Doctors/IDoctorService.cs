using Hospital.Application.Common;

namespace Hospital.Application.Doctors;

public interface IDoctorService
{
    Task<ApiResponse<List<DoctorDto>>> GetAllAsync(
        CancellationToken ct = default);

    Task<ApiResponse<DoctorDto>> GetByIdAsync(
        int id,
        CancellationToken ct = default);

    Task<ApiResponse<DoctorDto>> CreateAsync(
        CreateDoctorDto dto,
        CancellationToken ct = default);

    Task<ApiResponse<DoctorDto>> UpdateAsync(
        int id,
        UpdateDoctorDto dto,
        CancellationToken ct = default);

    Task<ApiResponse<DoctorDto>> DeactivateAsync(
        int id,
        CancellationToken ct = default);

    // ==================== PERSONAL CLINIC ROOM ====================

    Task<ApiResponse<DoctorClinicRoomDto>> GetMyClinicRoomAsync(
        int userId,
        CancellationToken ct = default);
}