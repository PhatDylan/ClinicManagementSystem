using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;
using Hospital.Domain.StockBatches;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

internal static class MedicationBatchStockHelper
{
    // =====================================================
    // VIETNAM TIME
    // =====================================================

    private static readonly TimeSpan VietnamOffset =
        TimeSpan.FromHours(7);

    internal static DateOnly Today =>
        DateOnly.FromDateTime(
            DateTimeOffset.UtcNow
                .ToOffset(VietnamOffset)
                .DateTime);


    // =====================================================
    // STOCK SNAPSHOT
    // =====================================================

    private sealed record StockSnapshot(
        Medication Medication,
        List<MedicationBatch> Batches
    );


    // =====================================================
    // REQUIRE TRANSACTION
    // =====================================================

    private static void RequireTransaction(
        HospitalDbContext db)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Thao tác tồn kho phải được thực hiện " +
                "bên trong transaction.");
        }
    }


    // =====================================================
    // CHECK BATCH EXPIRY
    // =====================================================

    private static bool IsUsable(
        MedicationBatch batch,
        DateOnly usableThrough)
    {
        return batch.Stock > 0 &&

               !string.IsNullOrWhiteSpace(
                   batch.BatchNumber) &&

               batch.ExpiryDate is DateOnly expiry &&

               expiry >= usableThrough;
    }


    // =====================================================
    // GET BATCHES
    // =====================================================

    internal static Task<List<MedicationBatch>>
        GetBatchesAsync(
            HospitalDbContext db,
            int medicationId,
            CancellationToken ct = default)
    {
        return db.MedicationBatches

            .AsNoTracking()

            .Where(b =>

                b.MedicationId == medicationId &&

                b.Stock > 0)

            .OrderBy(b => b.ExpiryDate == null)

            .ThenBy(b => b.ExpiryDate)

            .ThenBy(b => b.ReceivedAt)

            .ThenBy(b => b.Id)

            .ToListAsync(ct);
    }


    // =====================================================
    // READ STOCK SNAPSHOT
    // =====================================================

    private static async Task<StockSnapshot?> ReadAsync(
        HospitalDbContext db,
        int medicationId,
        CancellationToken ct)
    {
        var medication = await db.Medications

            .AsNoTracking()

            .FirstOrDefaultAsync(
                m => m.Id == medicationId,
                ct);

        if (medication is null)
        {
            return null;
        }

        var batches = await GetBatchesAsync(
            db,
            medicationId,
            ct);

        var totalBatchStock = batches.Sum(
            b => (long)b.Stock);

        // Tổng tồn kho của các lô phải bằng
        // tồn kho trong Medication.

        if (totalBatchStock != medication.Stock)
        {
            return null;
        }

        if (medication.ReservedStock < 0 ||

            medication.ReservedStock > medication.Stock)
        {
            return null;
        }

        return new StockSnapshot(
            medication,
            batches);
    }


    // =====================================================
    // VALIDATE DOCUMENT LINE
    // =====================================================

    private static bool IsValidLine(
        MedicationStockDocumentLine line)
    {
        return line.MedicationId > 0 &&

               line.Quantity > 0 &&

               line.BatchAllocations.Count == 0;
    }


    // =====================================================
    // RESERVE STOCK
    // =====================================================

    internal static async Task<bool> TryReserveAsync(
        HospitalDbContext db,
        int medicationId,
        int quantity,
        CancellationToken ct = default)
    {
        if (medicationId <= 0 || quantity <= 0)
        {
            return false;
        }

        RequireTransaction(db);

        var snapshot = await ReadAsync(
            db,
            medicationId,
            ct);

        if (snapshot is null ||
            !snapshot.Medication.IsActive)
        {
            return false;
        }

        var medication = snapshot.Medication;

        var today = Today;

        // Chỉ tính các lô còn hạn
        // và đã xác minh mã lô.

        var usableStock = snapshot.Batches

            .Where(b => IsUsable(b, today))

            .Sum(b => (long)b.Stock);

        var availableUsableStock = Math.Max(
            0L,
            usableStock - medication.ReservedStock);

        if (availableUsableStock < quantity)
        {
            return false;
        }

        var affected = await db.Medications

            .Where(m =>

                m.Id == medicationId &&

                m.IsActive &&

                m.Stock == medication.Stock &&

                m.ReservedStock ==
                    medication.ReservedStock &&

                m.Stock - m.ReservedStock >= quantity)

            .ExecuteUpdateAsync(
                setters => setters.SetProperty(

                    m => m.ReservedStock,

                    m => m.ReservedStock + quantity),

                ct);

        return affected == 1;
    }


    // =====================================================
    // IMPORT BATCH
    // =====================================================

    internal static async Task<bool> TryImportAsync(
        HospitalDbContext db,
        MedicationStockDocumentLine line,
        string batchNumber,
        DateOnly expiryDate,
        CancellationToken ct = default)
    {
        if (!IsValidLine(line))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(batchNumber))
        {
            return false;
        }

        batchNumber = batchNumber.Trim();

        if (batchNumber.Length > 100)
        {
            return false;
        }

        // Không cho nhập lô thuốc đã hết hạn.

        if (expiryDate < Today)
        {
            return false;
        }

        RequireTransaction(db);

        var snapshot = await ReadAsync(
            db,
            line.MedicationId,
            ct);

        if (snapshot is null ||
            !snapshot.Medication.IsActive)
        {
            return false;
        }

        var medication = snapshot.Medication;
        var matchingBatches = snapshot.Batches
            .Where(batch =>
                string.Equals(
                    batch.BatchNumber?.Trim(),
                    batchNumber,
                    StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matchingBatches.Any(
                batch => batch.ExpiryDate != expiryDate))
        {
            return false;
        }

        var existingBatch = matchingBatches
            .OrderBy(batch => batch.Id)
            .FirstOrDefault();

        if (existingBatch is not null &&
            existingBatch.Stock > int.MaxValue - line.Quantity)
        {
            return false;
        }

        // Kiểm tra tràn số nguyên.

        if (medication.Stock >
            int.MaxValue - line.Quantity)
        {
            return false;
        }

        // ==================== UPDATE TOTAL STOCK ====================

        var affected = await db.Medications

            .Where(m =>

                m.Id == line.MedicationId &&

                m.IsActive &&

                m.Stock == medication.Stock &&

                m.ReservedStock ==
                    medication.ReservedStock &&

                m.Stock <= int.MaxValue - line.Quantity)

            .ExecuteUpdateAsync(

                setters => setters.SetProperty(

                    m => m.Stock,

                    m => m.Stock + line.Quantity),

                ct);

        if (affected != 1)
        {
            return false;
        }

        // ==================== UPDATE OR CREATE MEDICATION BATCH ====================

        MedicationBatch? targetBatch;

        if (existingBatch is not null)
        {
            targetBatch = await db.MedicationBatches
                .FirstOrDefaultAsync(
                    batch =>
                        batch.Id == existingBatch.Id &&
                        batch.MedicationId == line.MedicationId &&
                        batch.Stock == existingBatch.Stock &&
                        batch.ExpiryDate == expiryDate &&
                        batch.BatchNumber == existingBatch.BatchNumber,
                    ct);

            if (targetBatch is null)
            {
                return false;
            }

            targetBatch.Stock += line.Quantity;
        }
        else
        {
            targetBatch = new MedicationBatch
            {
                MedicationId = line.MedicationId,

                BatchNumber = batchNumber,

                ExpiryDate = expiryDate,

                Stock = line.Quantity,

                ReceivedAt = DateTime.UtcNow
            };
        }

        // ==================== DOCUMENT ALLOCATION ====================

        var allocation = new MedicationStockDocumentLineBatch
        {
            Quantity = line.Quantity
        };

        if (existingBatch is null)
        {
            allocation.MedicationBatch = targetBatch;
        }
        else
        {
            allocation.MedicationBatchId = targetBatch.Id;
        }

        line.BatchAllocations.Add(allocation);

        // Lô mới được thêm cùng chứng từ; lô cũ được cập nhật trong transaction.
        return true;
    }


    // =====================================================
    // EXPORT BATCHES / DISPENSE
    // =====================================================

    internal static async Task<bool> TryExportAsync(
        HospitalDbContext db,
        MedicationStockDocumentLine line,
        IReadOnlyCollection<StockBatchSelection> selections,
        bool fromReserved,
        DateOnly usableThrough,
        CancellationToken ct = default)
    {
        if (!IsValidLine(line) ||

            selections is null ||

            selections.Count == 0)
        {
            return false;
        }

        if (selections.Any(s =>

                s.BatchId <= 0 ||

                s.Quantity <= 0))
        {
            return false;
        }

        // Không cho chọn trùng một lô.

        if (selections

                .Select(s => s.BatchId)

                .Distinct()

                .Count() != selections.Count)
        {
            return false;
        }

        var requestedQuantity = selections.Sum(
            s => (long)s.Quantity);

        // Tổng số lượng xuất từ các lô
        // phải bằng số lượng trên dòng phiếu.

        if (requestedQuantity != line.Quantity)
        {
            return false;
        }

        RequireTransaction(db);

        var snapshot = await ReadAsync(
            db,
            line.MedicationId,
            ct);

        if (snapshot is null ||
            !snapshot.Medication.IsActive)
        {
            return false;
        }

        var medication = snapshot.Medication;

        var today = Today;

        if (usableThrough < today)
        {
            usableThrough = today;
        }

        var batchMap = snapshot.Batches.ToDictionary(
            b => b.Id);

        // =====================================================
        // VALIDATE ALL SELECTED BATCHES
        // =====================================================

        foreach (var selection in selections)
        {
            if (!batchMap.TryGetValue(
                selection.BatchId,
                out var batch))
            {
                return false;
            }

            if (batch.Stock < selection.Quantity)
            {
                return false;
            }

            // Khi cấp phát đơn thuốc:
            // - Không được cấp lô hết hạn.
            // - Không được cấp lô chưa xác minh.
            // - Phải đủ hạn theo ngày yêu cầu.

            if (fromReserved &&
                !IsUsable(batch, usableThrough))
            {
                return false;
            }
        }

        // =====================================================
        // VALIDATE TOTAL STOCK
        // =====================================================

        if (medication.Stock < line.Quantity)
        {
            return false;
        }

        if (fromReserved)
        {
            // Cấp phát từ tồn kho đã giữ.

            if (medication.ReservedStock < line.Quantity)
            {
                return false;
            }
        }
        else
        {
            // Xuất thủ công không được lấy phần
            // tồn kho đã giữ cho các đơn thuốc.

            if (medication.Stock -
                medication.ReservedStock < line.Quantity)
            {
                return false;
            }

            var usableStock = snapshot.Batches

                .Where(b => IsUsable(b, today))

                .Sum(b => (long)b.Stock);

            var usableQuantityToExport = selections

                .Where(s =>
                    IsUsable(batchMap[s.BatchId], today))

                .Sum(s => (long)s.Quantity);

            // Nếu xuất thuốc còn hạn thì phải đảm bảo
            // phần còn lại đủ cho những đơn đã giữ chỗ.
            //
            // Thuốc hết hạn hoặc chưa xác minh có thể
            // xuất thủ công để xử lý kho, nhưng không
            // được xuất bằng luồng cấp phát bệnh nhân.

            if (usableQuantityToExport > 0 &&

                usableStock - usableQuantityToExport <
                    medication.ReservedStock)
            {
                return false;
            }
        }

        // =====================================================
        // UPDATE MEDICATION STOCK
        // =====================================================

        var medicationQuery = db.Medications

            .Where(m =>

                m.Id == medication.Id &&

                m.IsActive &&

                m.Stock == medication.Stock &&

                m.ReservedStock ==
                    medication.ReservedStock);

        int affectedMedication;

        if (fromReserved)
        {
            affectedMedication =
                await medicationQuery

                    .Where(m =>

                        m.Stock >= line.Quantity &&

                        m.ReservedStock >= line.Quantity)

                    .ExecuteUpdateAsync(

                        setters => setters

                            .SetProperty(

                                m => m.Stock,

                                m => m.Stock - line.Quantity)

                            .SetProperty(

                                m => m.ReservedStock,

                                m => m.ReservedStock -
                                     line.Quantity),

                        ct);
        }
        else
        {
            affectedMedication =
                await medicationQuery

                    .Where(m =>

                        m.Stock - m.ReservedStock >=
                            line.Quantity)

                    .ExecuteUpdateAsync(

                        setters => setters.SetProperty(

                            m => m.Stock,

                            m => m.Stock - line.Quantity),

                        ct);
        }

        if (affectedMedication != 1)
        {
            return false;
        }

        // =====================================================
        // UPDATE SELECTED BATCHES
        // =====================================================

        foreach (var selection in selections
            .OrderBy(s => s.BatchId))
        {
            var batch = batchMap[selection.BatchId];

            var batchQuery = db.MedicationBatches

                .Where(b =>

                    b.Id == selection.BatchId &&

                    b.MedicationId == line.MedicationId &&

                    b.Stock == batch.Stock &&

                    b.Stock >= selection.Quantity);

            if (fromReserved)
            {
                batchQuery = batchQuery.Where(b =>

                    b.BatchNumber != null &&

                    b.ExpiryDate.HasValue &&

                    b.ExpiryDate.Value >= usableThrough);
            }

            var affectedBatch =
                await batchQuery.ExecuteUpdateAsync(

                    setters => setters.SetProperty(

                        b => b.Stock,

                        b => b.Stock - selection.Quantity),

                    ct);

            if (affectedBatch != 1)
            {
                // Không được return false ở đây
                // vì tổng tồn kho đã bị cập nhật.
                //
                // Throw để rollback toàn bộ transaction.

                throw new DbUpdateConcurrencyException(
                    "Tồn kho của lô thuốc vừa thay đổi.");
            }
        }

        // =====================================================
        // ADD DOCUMENT ALLOCATIONS
        // =====================================================

        foreach (var selection in selections)
        {
            line.BatchAllocations.Add(
                new MedicationStockDocumentLineBatch
                {
                    MedicationBatchId = selection.BatchId,

                    Quantity = selection.Quantity
                });
        }

        return true;
    }


    // =====================================================
    // RELEASE RESERVED STOCK
    // =====================================================

    internal static async Task<bool> TryReleaseAsync(
        HospitalDbContext db,
        int medicationId,
        int quantity,
        CancellationToken ct = default)
    {
        if (medicationId <= 0 || quantity <= 0)
        {
            return false;
        }

        RequireTransaction(db);

        // Vẫn cho giải phóng thuốc đã giữ
        // kể cả thuốc đã ngừng hoạt động.

        var affected = await db.Medications

            .Where(m =>

                m.Id == medicationId &&

                m.ReservedStock >= quantity)

            .ExecuteUpdateAsync(

                setters => setters.SetProperty(

                    m => m.ReservedStock,

                    m => m.ReservedStock - quantity),

                ct);

        return affected == 1;
    }


    // =====================================================
    // VALIDATE DOCUMENT BEFORE SAVE
    // =====================================================

    internal static void ValidateDocument(
        MedicationStockDocument document)
    {
        if (document.Lines.Count == 0)
        {
            throw new InvalidOperationException(
                "Phiếu kho không có dòng thuốc.");
        }

        foreach (var line in document.Lines)
        {
            if (line.MedicationId <= 0 ||

                line.Quantity <= 0 ||

                line.BatchAllocations.Count == 0 ||

                line.BatchAllocations.Any(a =>
                    a.Quantity <= 0))
            {
                throw new InvalidOperationException(
                    "Dòng phiếu kho chưa có dữ liệu lô hợp lệ.");
            }

            var allocatedQuantity =
                line.BatchAllocations.Sum(
                    a => (long)a.Quantity);

            if (allocatedQuantity != line.Quantity)
            {
                throw new InvalidOperationException(
                    "Số lượng theo lô không khớp dòng phiếu kho.");
            }
        }
    }
}