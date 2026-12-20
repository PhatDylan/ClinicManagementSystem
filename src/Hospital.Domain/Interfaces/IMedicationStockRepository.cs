using Hospital.Domain.Entities;
using Hospital.Domain.StockBatches;

namespace Hospital.Domain.Interfaces;

public interface IMedicationStockRepository
{
    // ==================== AUTHORIZATION ====================

    Task<bool> IsActiveAdminAsync(
        int userId,
        CancellationToken ct = default);

    // ==================== MEDICATION ====================

    Task<List<Medication>> GetMedicationsByIdsAsync(
        IEnumerable<int> ids,
        CancellationToken ct = default);

    Task<List<Medication>> GetAlertMedicationsAsync(
        CancellationToken ct = default);

    // ==================== MEDICATION BATCH ====================

    Task<List<MedicationBatch>> GetBatchesAsync(
        int medicationId,
        CancellationToken ct = default);

    // ==================== STOCK DOCUMENT ====================

    Task<List<MedicationStockDocument>> GetRecentDocumentsAsync(
        int take,
        CancellationToken ct = default);

    Task<MedicationStockDocument?> GetByRequestIdAsync(
        Guid requestId,
        CancellationToken ct = default);

    // ==================== LEGACY METHODS ====================

    // Giữ chữ ký cũ trong giai đoạn chuyển đổi Service.

    Task<bool> TryImportAsync(
        int medicationId,
        int quantity,
        CancellationToken ct = default);

    Task<bool> TryExportAvailableAsync(
        int medicationId,
        int quantity,
        CancellationToken ct = default);

    // ==================== IMPORT BATCH ====================

    Task<bool> TryImportBatchAsync(
        MedicationStockDocumentLine documentLine,
        string batchNumber,
        DateOnly expiryDate,
        CancellationToken ct = default);

    // ==================== EXPORT BATCHES ====================

    Task<bool> TryExportBatchesAsync(
        MedicationStockDocumentLine documentLine,
        IReadOnlyCollection<StockBatchSelection> selections,
        CancellationToken ct = default);

    // ==================== ADD DOCUMENT ====================

    Task AddDocumentAsync(
        MedicationStockDocument document,
        CancellationToken ct = default);

    // ==================== STOCK THRESHOLD ====================

    Task<bool> TryUpdateThresholdAsync(
        int medicationId,
        int threshold,
        CancellationToken ct = default);


    // ==================== STOCKTAKE ====================

    Task<Medication?> GetMedicationForStocktakeAsync(
        int medicationId,
        CancellationToken ct = default);

    Task<MedicationStocktake?> GetStocktakeByRequestIdAsync(
        Guid requestId,
        CancellationToken ct = default);

    Task<MedicationStocktake?> GetStocktakeByIdAsync(
        int stocktakeId,
        CancellationToken ct = default);

    Task AddStocktakeAsync(
        MedicationStocktake stocktake,
        CancellationToken ct = default);

    // ==================== STOCKTAKE ALLOCATION ====================

    Task AddMedicationBatchAsync(
        MedicationBatch batch,
        CancellationToken ct = default);

    Task AddStocktakeAllocationAsync(
        MedicationStocktakeAllocation allocation,
        CancellationToken ct = default);

    Task<List<MedicationStocktake>> GetStocktakesByMedicationIdAsync(
        int medicationId,
        CancellationToken ct = default);


    Task<MedicationStocktakeAllocation?> GetAllocationByRequestIdAsync(
        Guid requestId,
        CancellationToken ct = default);

    // ==================== TRANSACTION ====================

    Task SaveChangesAsync(
        CancellationToken ct = default);

    Task<T> InTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default);
}