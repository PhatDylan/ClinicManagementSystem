using Hospital.Application.Common;

namespace Hospital.Application.MedicalRecords;

public interface IMedicalRecordService
{
    Task<ApiResponse<MedicalRecordDto>>
        CreateAsync(
            int doctorUserId,
            CreateMedicalRecordDto dto,
            CancellationToken ct = default);

    Task<ApiResponse<MedicalRecordDto>>
        GetByIdAsync(
            int actorUserId,
            int id,
            CancellationToken ct = default);

    Task<ApiResponse<MedicalRecordDto>>
        GetByAppointmentIdAsync(
            int actorUserId,
            int appointmentId,
            CancellationToken ct = default);

    Task<ApiResponse<List<MedicalRecordDto>>>
        GetDoctorRecordsAsync(
            int doctorUserId,
            CancellationToken ct = default);

    Task<ApiResponse<List<MedicalRecordDto>>>
        GetPatientHistoryAsync(
            int patientUserId,
            CancellationToken ct = default);

    Task<ApiResponse<MedicalRecordDto>>
        UpdateAsync(
            int doctorUserId,
            int id,
            UpdateMedicalRecordDto dto,
            CancellationToken ct = default);

    Task<ApiResponse<MedicalRecordDto>>
        CompleteAsync(
            int doctorUserId,
            int id,
            CancellationToken ct = default);

    Task<ApiResponse<MedicalRecordDto>>
        CompleteByAppointmentAsync(
            int doctorUserId,
            int appointmentId,
            CancellationToken ct = default);

    // ==================== FOLLOW-UP ====================

    Task<ApiResponse<MedicalRecordDto>>
        GetPreviousMedicalRecordAsync(
            int doctorUserId,
            int medicalRecordId,
            CancellationToken ct = default);
}