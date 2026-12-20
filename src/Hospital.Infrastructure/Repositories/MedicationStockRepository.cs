using System.Data;
using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;
using Hospital.Domain.StockBatches;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class MedicationStockRepository(
    HospitalDbContext db)
    : IMedicationStockRepository
{
    // ==================== AUTHORIZATION ====================

    public Task<bool> IsActiveAdminAsync(
        int userId,
        CancellationToken ct = default)
    {
        return db.Users
            .AsNoTracking()
            .AnyAsync(u =>
                u.Id == userId &&
                u.IsActive &&
                u.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Admin"),
                ct);
    }

    // ==================== MEDICATIONS ====================

    public Task<List<Medication>> GetMedicationsByIdsAsync(
        IEnumerable<int> ids,
        CancellationToken ct = default)
    {
        var keys = ids.Distinct().ToArray();

        return db.Medications
            .AsNoTracking()
            .Where(m => keys.Contains(m.Id))
            .ToListAsync(ct);
    }

    // ==================== MEDICATION BATCHES ====================

    public Task<List<MedicationBatch>> GetBatchesAsync(
        int medicationId,
        CancellationToken ct = default)
    {
        return MedicationBatchStockHelper.GetBatchesAsync(
            db,
            medicationId,
            ct);
    }

    // ==================== STOCK ALERT DATA ====================

    public Task<List<Medication>> GetAlertMedicationsAsync(
        CancellationToken ct = default)
    {
        // Lấy tất cả thuốc đang hoạt động.
        // Application Service sẽ phân loại cảnh báo
        // dựa trên số lượng và hạn sử dụng từng lô.

        return db.Medications
            .AsNoTracking()
            .Where(m => m.IsActive)
            .Include(m => m.Batches)
            .AsSplitQuery()
            .OrderBy(m => m.Name)
            .ToListAsync(ct);
    }

    // ==================== STOCK DOCUMENT QUERY ====================

    private IQueryable<MedicationStockDocument> DocumentQuery()
    {
        return db.MedicationStockDocuments

            .AsNoTracking()

            .Include(d => d.CreatedByUser)

            .Include(d => d.Lines)
                .ThenInclude(line => line.Medication)

            .Include(d => d.Lines)
                .ThenInclude(line => line.BatchAllocations)
                    .ThenInclude(a => a.MedicationBatch)

            .AsSplitQuery();
    }

    // ==================== GET DOCUMENTS ====================

    public Task<List<MedicationStockDocument>>
        GetRecentDocumentsAsync(
            int take,
            CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 200);

        return DocumentQuery()
            .OrderByDescending(d => d.PostedAt)
            .ThenByDescending(d => d.Id)
            .Take(take)
            .ToListAsync(ct);
    }

    // ==================== GET DOCUMENT BY REQUEST ====================

    public Task<MedicationStockDocument?> GetByRequestIdAsync(
        Guid requestId,
        CancellationToken ct = default)
    {
        return DocumentQuery()
            .FirstOrDefaultAsync(
                d => d.RequestId == requestId,
                ct);
    }

    // ==================== LEGACY METHODS ====================

    // Không cho ghi nhận tồn kho mà không xác định lô.

    public Task<bool> TryImportAsync(
        int medicationId,
        int quantity,
        CancellationToken ct = default)
    {
        return Task.FromResult(false);
    }

    public Task<bool> TryExportAvailableAsync(
        int medicationId,
        int quantity,
        CancellationToken ct = default)
    {
        return Task.FromResult(false);
    }

    // ==================== IMPORT BATCH ====================

    public Task<bool> TryImportBatchAsync(
        MedicationStockDocumentLine documentLine,
        string batchNumber,
        DateOnly expiryDate,
        CancellationToken ct = default)
    {
        return MedicationBatchStockHelper.TryImportAsync(
            db,
            documentLine,
            batchNumber,
            expiryDate,
            ct);
    }

    // ==================== EXPORT BATCHES ====================

    public Task<bool> TryExportBatchesAsync(
        MedicationStockDocumentLine documentLine,
        IReadOnlyCollection<StockBatchSelection> selections,
        CancellationToken ct = default)
    {
        return MedicationBatchStockHelper.TryExportAsync(
            db,
            documentLine,
            selections,
            fromReserved: false,
            usableThrough: MedicationBatchStockHelper.Today,
            ct: ct);
    }

    // ==================== ADD DOCUMENT ====================

    public async Task AddDocumentAsync(
        MedicationStockDocument document,
        CancellationToken ct = default)
    {
        MedicationBatchStockHelper.ValidateDocument(document);

        await db.MedicationStockDocuments.AddAsync(
            document,
            ct);
    }

    // ==================== UPDATE THRESHOLD ====================

    public async Task<bool> TryUpdateThresholdAsync(
        int medicationId,
        int threshold,
        CancellationToken ct = default)
    {
        if (medicationId <= 0 || threshold < 0)
        {
            return false;
        }

        var affected = await db.Medications
            .Where(m => m.Id == medicationId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    m => m.LowStockThreshold,
                    threshold),
                ct);

        return affected == 1;
    }

    // ==================== STOCKTAKE ====================

    public Task<Medication?> GetMedicationForStocktakeAsync(
        int medicationId,
        CancellationToken ct = default)
    {
        return db.Medications
            .Include(m => m.Batches)
            .AsSplitQuery()
            .FirstOrDefaultAsync(
                m => m.Id == medicationId,
                ct);
    }

    public Task<MedicationStocktake?> GetStocktakeByRequestIdAsync(
        Guid requestId,
        CancellationToken ct = default)
    {
        return StocktakeQuery()
            .FirstOrDefaultAsync(
                x => x.RequestId == requestId,
                ct);
    }

    public Task<MedicationStocktake?> GetStocktakeByIdAsync(
        int stocktakeId,
        CancellationToken ct = default)
    {
        return StocktakeQuery()
            .FirstOrDefaultAsync(
                x => x.Id == stocktakeId,
                ct);
    }

    private IQueryable<MedicationStocktake> StocktakeQuery()
    {
        return db.MedicationStocktakes
            .Include(x => x.Medication)
            .Include(x => x.CountedByUser)
            .Include(x => x.BatchSnapshots)
                .ThenInclude(x => x.SourceBatch)
            .Include(x => x.Allocations)
                .ThenInclude(x => x.SourceBatch)
            .Include(x => x.Allocations)
                .ThenInclude(x => x.TargetBatch)
            .AsSplitQuery();
    }

    public async Task AddStocktakeAsync(
        MedicationStocktake stocktake,
        CancellationToken ct = default)
    {
        await db.MedicationStocktakes.AddAsync(
            stocktake,
            ct);
    }

    // ==================== STOCKTAKE ALLOCATION ====================

    public async Task AddMedicationBatchAsync(
        MedicationBatch batch,
        CancellationToken ct = default)
    {
        await db.MedicationBatches.AddAsync(
            batch,
            ct);
    }

    public async Task AddStocktakeAllocationAsync(
        MedicationStocktakeAllocation allocation,
        CancellationToken ct = default)
    {
        await db.MedicationStocktakeAllocations.AddAsync(
            allocation,
            ct);
    }

    public Task<List<MedicationStocktake>>
    GetStocktakesByMedicationIdAsync(
        int medicationId,
        CancellationToken ct = default)
    {
        return StocktakeQuery()
            .Where(x => x.MedicationId == medicationId)
            .OrderByDescending(x => x.CountedAtUtc)
            .ThenByDescending(x => x.Id)
            .ToListAsync(ct);
    }

    public Task<MedicationStocktakeAllocation?>
    GetAllocationByRequestIdAsync(
        Guid requestId,
        CancellationToken ct = default)
    {
        return db.MedicationStocktakeAllocations
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.RequestId == requestId,
                ct);
    }

    // ==================== SAVE CHANGES ====================

    public Task SaveChangesAsync(
        CancellationToken ct = default)
    {
        return db.SaveChangesAsync(ct);
    }

    // ==================== TRANSACTION ====================

    public async Task<T> InTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default)
    {
        await using var tx =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                ct);

        try
        {
            var result = await action(ct);

            await tx.CommitAsync(ct);

            return result;
        }
        catch
        {
            try
            {
                await tx.RollbackAsync(
                    CancellationToken.None);
            }
            finally
            {
                db.ChangeTracker.Clear();
            }

            throw;
        }
    }
}