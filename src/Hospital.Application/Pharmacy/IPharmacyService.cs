using Hospital.Application.Common;
using Hospital.Domain.Entities;

namespace Hospital.Application.Pharmacy;

public interface IPharmacyService : IServiceBase<Medication, MedicationDto, CreateMedicationDto, int>
{
    Task<ApiResponse<List<MedicationDto>>> GetMedicationsAsync(CancellationToken ct = default);

    Task<ApiResponse<MedicationDto>> CreateMedicationAsync(CreateMedicationDto dto, CancellationToken ct = default);

    Task<ApiResponse<PrescriptionDto>> CreatePrescriptionAsync(int doctorUserId, CreatePrescriptionDto dto, CancellationToken ct = default);

    Task<ApiResponse<MedicationDto>> UpdateMedicationAsync(int medicationId, UpdateMedicationDto dto, CancellationToken ct = default);

    Task<ApiResponse<PrescriptionDto>> ConfirmPrescriptionAsync(int doctorUserId, int prescriptionId, CancellationToken ct = default);

    Task<ApiResponse<PrescriptionDto>> GetPrescriptionAsync(int actorUserId, int prescriptionId, CancellationToken ct = default);

    Task<ApiResponse<List<PrescriptionDto>>> GetMyPrescriptionsAsync(int patientUserId, CancellationToken ct = default);

    Task<ApiResponse<List<PrescriptionDto>>> GetPendingPrescriptionsAsync(int pharmacistUserId, CancellationToken ct = default);

    Task<ApiResponse<List<DispensationDto>>> DispensePrescriptionAsync(int pharmacistUserId, int prescriptionId, DispensePrescriptionDto dto, CancellationToken ct = default);

    Task<ApiResponse<PrescriptionPreparationDto>> GetPreparationAsync(int pharmacistUserId, int prescriptionId, CancellationToken ct = default);

    // Pharmacist lưu số lượng thuốc đã soạn
    Task<ApiResponse<PrescriptionPreparationDto>> SavePreparationAsync(int pharmacistUserId, int prescriptionId, SavePrescriptionPreparationDto dto, CancellationToken ct = default);

    Task<ApiResponse<PrescriptionDto>> CancelPrescriptionAsync(int doctorUserId, int prescriptionId, CancellationToken ct = default);

}