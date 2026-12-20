using Hospital.Domain.Entities;
using Hospital.Domain.StockBatches;

namespace Hospital.Domain.Interfaces;

public interface IPharmacyRepository
    : IRepositoryBase<Medication, int>
{
    // ==================== MEDICATION ====================

    Task<List<Medication>> GetMedicationsAsync(
        CancellationToken ct = default);

    Task<Medication?> GetMedicationByIdAsync(
        int id,
        CancellationToken ct = default);

    Task<List<Medication>> GetMedicationsByIdsAsync(
        IEnumerable<int> ids,
        CancellationToken ct = default);

    Task AddMedicationAsync(
        Medication medication,
        CancellationToken ct = default);

    // ==================== MEDICATION BATCH ====================

    Task<List<MedicationBatch>> GetBatchesAsync(
        int medicationId,
        CancellationToken ct = default);

    // ==================== MEDICAL RECORD ====================

    Task<MedicalRecord?> GetMedicalRecordAsync(
        int id,
        CancellationToken ct = default);

    // ==================== PRESCRIPTION ====================

    Task<Prescription?> GetPrescriptionAsync(
        int id,
        CancellationToken ct = default);

    Task<bool> PrescriptionExistsAsync(
        int medicalRecordId,
        CancellationToken ct = default);

    Task<List<Prescription>> GetMyPrescriptionsAsync(
        int patientUserId,
        CancellationToken ct = default);

    Task<List<Prescription>> GetPendingPrescriptionsAsync(
        CancellationToken ct = default);

    Task AddPrescriptionAsync(
        Prescription prescription,
        CancellationToken ct = default);

    // ==================== AUTHORIZATION ====================

    Task<bool> IsAssignedDoctorAsync(
        int actorUserId,
        int medicalRecordId,
        CancellationToken ct = default);

    Task<bool> IsActivePharmacistAsync(
        int userId,
        CancellationToken ct = default);

    Task<bool> IsPatientOwnerAsync(
        int userId,
        int medicalRecordId,
        CancellationToken ct = default);

    // ==================== DISPENSATION ====================

    Task<bool> HasDispensationsAsync(
        int prescriptionId,
        CancellationToken ct = default);

    Task AddDispensationsAsync(
        IEnumerable<MedicationDispensation> items,
        CancellationToken ct = default);

    // ==================== PREPARATION ====================

    Task<List<PrescriptionPreparationLine>>
        GetPreparationLinesAsync(
            int prescriptionId,
            CancellationToken ct = default);

    Task SavePreparationLinesAsync(
        IEnumerable<PrescriptionPreparationLine> lines,
        CancellationToken ct = default);

    Task<bool> IsPreparationReadyAsync(
        int prescriptionId,
        CancellationToken ct = default);

    // ==================== RESERVE STOCK ====================

    // Chỉ giữ chỗ dựa trên tồn kho còn hạn
    // và đã xác minh mã lô.

    Task<bool> TryReserveStockAsync(
        int medicationId,
        int quantity,
        CancellationToken ct = default);

    // Hàm cũ, giữ tạm để tương thích Service hiện tại.

    Task<bool> TryDispenseReservedStockAsync(
        int medicationId,
        int quantity,
        CancellationToken ct = default);

    // Cấp phát theo những lô thuốc đã được
    // dược sĩ lựa chọn và xác minh.

    Task<bool> TryDispenseReservedBatchesAsync(
        MedicationStockDocumentLine documentLine,
        IReadOnlyCollection<StockBatchSelection> selections,
        DateOnly usableThrough,
        CancellationToken ct = default);

    // Giải phóng tồn kho đã giữ.

    Task<bool> TryReleaseReservedStockAsync(
        int medicationId,
        int quantity,
        CancellationToken ct = default);

    // ==================== STOCK DOCUMENT ====================

    Task AddStockDocumentAsync(
        MedicationStockDocument document,
        CancellationToken ct = default);

    // ==================== TRANSACTION ====================

    Task SaveChangesAsync(
        CancellationToken ct = default);

    Task<T> InTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default);
}