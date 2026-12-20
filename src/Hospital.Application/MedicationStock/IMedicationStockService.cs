using Hospital.Application.Common;

namespace Hospital.Application.MedicationStock;

public interface IMedicationStockService
{
    Task<ApiResponse<List<StockDocumentDto>>> GetDocumentsAsync(int adminUserId, int take = 50, CancellationToken ct = default);

    Task<ApiResponse<List<MedicationBatchDto>>> GetBatchesAsync(int adminUserId, int medicationId, CancellationToken ct = default);

    Task<ApiResponse<List<MedicationStockAlertDto>>> GetAlertsAsync(int adminUserId, CancellationToken ct = default);

    Task<ApiResponse<StockDocumentDto>> PostAsync(int adminUserId, PostStockDocumentDto dto, CancellationToken ct = default);

    Task<ApiResponse<int>> UpdateThresholdAsync(int adminUserId, int medicationId, UpdateStockThresholdDto dto, CancellationToken ct = default);

    Task<ApiResponse<MedicationStocktakeDto>> CreateStocktakeAsync(
    int adminUserId,
    CreateMedicationStocktakeDto dto,
    CancellationToken ct = default);

    Task<ApiResponse<MedicationStocktakeDto>> VerifyUnverifiedBatchAsync(
        int adminUserId,
        VerifyUnverifiedMedicationBatchDto dto,
        CancellationToken ct = default);

    Task<ApiResponse<List<MedicationStocktakeDto>>> GetStocktakesAsync(
        int adminUserId,
        int medicationId,
        CancellationToken ct = default);

    Task<ApiResponse<MedicationStocktakeDto>> GetStocktakeByIdAsync(
        int adminUserId,
        int stocktakeId,
        CancellationToken ct = default);

    Task<ApiResponse<MedicationStocktakeDto>> AllocateStocktakeAsync(
        int adminUserId,
        int stocktakeId,
        AllocateMedicationStocktakeDto dto,
        CancellationToken ct = default);
}