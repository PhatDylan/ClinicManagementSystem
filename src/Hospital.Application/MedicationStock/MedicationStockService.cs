
using Hospital.Application.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Application.Interfaces;
using Hospital.Domain.StockBatches;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Application.MedicationStock;

public sealed class MedicationStockService(
    IMedicationStockRepository repo, ICacheService cache)
    : IMedicationStockService
{
    // =====================================================
    // CONSTANTS
    // =====================================================

    private const string MedicationsCacheKey = "pharmacy:medications:all";

    private const int ExpiryWarningDays = 30;

    private const string Valid = "Valid";
    private const string ExpiringSoon = "ExpiringSoon";
    private const string Expired = "Expired";
    private const string Unverified = "Unverified";

    private static readonly TimeSpan VietnamOffset =
        TimeSpan.FromHours(7);

    private static DateOnly Today =>
        DateOnly.FromDateTime(
            DateTimeOffset.UtcNow
                .ToOffset(VietnamOffset)
                .DateTime);

    // =====================================================
    // CHECK EXPIRY STATUS
    // =====================================================

    private static string GetExpiryStatus(
        MedicationBatch batch,
        DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(batch.BatchNumber) ||
            !batch.ExpiryDate.HasValue)
        {
            return Unverified;
        }

        var expiryDate = batch.ExpiryDate.Value;

        if (expiryDate < today)
        {
            return Expired;
        }

        if (expiryDate <= today.AddDays(ExpiryWarningDays))
        {
            return ExpiringSoon;
        }

        return Valid;
    }

    // =====================================================
    // MAP MEDICATION BATCH
    // =====================================================

    private static MedicationBatchDto MapBatch(
        MedicationBatch batch,
        DateOnly today)
    {
        var status = GetExpiryStatus(batch, today);

        return new MedicationBatchDto
        {
            Id = batch.Id,
            MedicationId = batch.MedicationId,
            BatchNumber = batch.BatchNumber,
            ExpiryDate = batch.ExpiryDate,
            Stock = batch.Stock,

            ReceivedAt = DateTime.SpecifyKind(
                batch.ReceivedAt,
                DateTimeKind.Utc),

            DaysUntilExpiry =
                batch.ExpiryDate.HasValue
                    ? batch.ExpiryDate.Value.DayNumber -
                      today.DayNumber
                    : null,

            ExpiryStatus = status,

            IsUsable = batch.Stock > 0 &&
                       (status == Valid ||
                        status == ExpiringSoon)
        };
    }

    // =====================================================
    // MAP STOCK DOCUMENT
    // =====================================================

    private static StockDocumentDto Map(
        MedicationStockDocument document)
    {
        return new StockDocumentDto
        {
            Id = document.Id,
            RequestId = document.RequestId,
            Type = document.Type,
            Source = document.Source,
            CreatedByUserId = document.CreatedByUserId,
            CreatedByUsername = document.CreatedByUser?.Username,
            PrescriptionId = document.PrescriptionId,

            PostedAt = DateTime.SpecifyKind(
                document.PostedAt,
                DateTimeKind.Utc),

            Notes = document.Notes,

            Lines = document.Lines
                .OrderBy(line => line.Id)
                .Select(line => new StockDocumentLineDto
                {
                    MedicationId = line.MedicationId,
                    MedicationName = line.Medication?.Name ?? "",
                    Unit = line.Medication?.Unit ?? "",
                    Quantity = line.Quantity,
                    UnitCost = line.UnitCost,

                    Batches = line.BatchAllocations
                        .OrderBy(a => a.MedicationBatchId)
                        .Select(a => new StockDocumentBatchDto
                        {
                            BatchId = a.MedicationBatchId,
                            BatchNumber =
                                a.MedicationBatch?.BatchNumber,
                            ExpiryDate =
                                a.MedicationBatch?.ExpiryDate,
                            Quantity = a.Quantity
                        })
                        .ToList()
                })
                .ToList()
        };
    }

    // =====================================================
    // MAP STOCK ALERT
    // =====================================================

    private static MedicationStockAlertDto MapAlert(
        Medication medication,
        DateOnly today)
    {
        var batches = medication.Batches
            .Where(b => b.Stock > 0)
            .Select(b => new
            {
                Batch = b,
                Status = GetExpiryStatus(b, today)
            })
            .ToList();

        var totalBatchStock = batches.Sum(
            x => (long)x.Batch.Stock);

        var hasStockMismatch =
            totalBatchStock != medication.Stock ||
            medication.Batches.Any(b => b.Stock < 0) ||
            medication.ReservedStock < 0 ||
            medication.ReservedStock > medication.Stock;

        var usableStock = batches
            .Where(x =>
                x.Status == Valid ||
                x.Status == ExpiringSoon)
            .Sum(x => (long)x.Batch.Stock);

        var usableAvailableStock = hasStockMismatch
            ? 0L
            : Math.Max(
                0L,
                usableStock - medication.ReservedStock);

        var reservationShortage = Math.Max(
            0L,
            medication.ReservedStock - usableStock);

        var expiringSoon = batches
            .Where(x => x.Status == ExpiringSoon)
            .ToList();

        var expired = batches
            .Where(x => x.Status == Expired)
            .ToList();

        var unverified = batches
            .Where(x => x.Status == Unverified)
            .ToList();

        string alertLevel;

        if (hasStockMismatch)
        {
            alertLevel = "StockMismatch";
        }
        else if (reservationShortage > 0)
        {
            alertLevel = "ReservationShortage";
        }
        else if (usableAvailableStock <= 0)
        {
            alertLevel = "OutOfStock";
        }
        else if (usableAvailableStock <=
                 medication.LowStockThreshold)
        {
            alertLevel = "LowStock";
        }
        else if (expiringSoon.Count > 0 ||
                 expired.Count > 0 ||
                 unverified.Count > 0)
        {
            alertLevel = "Expiry";
        }
        else
        {
            alertLevel = "Normal";
        }

        return new MedicationStockAlertDto
        {
            MedicationId = medication.Id,
            MedicationName = medication.Name,
            Unit = medication.Unit,
            Stock = medication.Stock,
            ReservedStock = medication.ReservedStock,

            AvailableStock =
                medication.Stock - medication.ReservedStock,

            LowStockThreshold = medication.LowStockThreshold,

            UsableStock = usableStock,
            UsableAvailableStock = usableAvailableStock,
            ReservationShortage = reservationShortage,

            ExpiringSoonBatchCount = expiringSoon.Count,
            ExpiringSoonStock = expiringSoon.Sum(
                x => (long)x.Batch.Stock),

            ExpiredBatchCount = expired.Count,
            ExpiredStock = expired.Sum(
                x => (long)x.Batch.Stock),

            UnverifiedBatchCount = unverified.Count,
            UnverifiedStock = unverified.Sum(
                x => (long)x.Batch.Stock),

            ExpiryWarningDays = ExpiryWarningDays,
            HasStockMismatch = hasStockMismatch,
            AlertLevel = alertLevel
        };
    }

    // =====================================================
    // ALERT PRIORITY
    // =====================================================

    private static int AlertPriority(
        MedicationStockAlertDto item)
    {
        if (item.HasStockMismatch) return 0;
        if (item.ReservationShortage > 0) return 1;
        if (item.ExpiredBatchCount > 0) return 2;
        if (item.UnverifiedBatchCount > 0) return 3;
        if (item.UsableAvailableStock <= 0) return 4;

        if (item.UsableAvailableStock <=
            item.LowStockThreshold)
        {
            return 5;
        }

        if (item.ExpiringSoonBatchCount > 0) return 6;

        return 7;
    }

    // =====================================================
    // GET STOCK DOCUMENTS
    // =====================================================

    public async Task<ApiResponse<List<StockDocumentDto>>>
        GetDocumentsAsync(
            int adminUserId,
            int take = 50,
            CancellationToken ct = default)
    {
        if (!await repo.IsActiveAdminAsync(adminUserId, ct))
        {
            return ApiResponse<List<StockDocumentDto>>.Fail(
                "Bạn không có quyền xem phiếu kho.", 403);
        }

        var documents = await repo.GetRecentDocumentsAsync(
            Math.Clamp(take, 1, 200), ct);

        return ApiResponse<List<StockDocumentDto>>.Ok(
            documents.Select(Map).ToList(),
            "Lấy lịch sử nhập xuất kho thành công.");
    }

    // =====================================================
    // GET MEDICATION BATCHES
    // =====================================================

    public async Task<ApiResponse<List<MedicationBatchDto>>>
        GetBatchesAsync(
            int adminUserId,
            int medicationId,
            CancellationToken ct = default)
    {
        if (!await repo.IsActiveAdminAsync(adminUserId, ct))
        {
            return ApiResponse<List<MedicationBatchDto>>.Fail(
                "Bạn không có quyền xem lô thuốc.", 403);
        }

        if (medicationId <= 0)
        {
            return ApiResponse<List<MedicationBatchDto>>.Fail(
                "Mã thuốc không hợp lệ.", 400);
        }

        var medications = await repo.GetMedicationsByIdsAsync(
            new[] { medicationId }, ct);

        if (medications.Count == 0)
        {
            return ApiResponse<List<MedicationBatchDto>>.Fail(
                "Không tìm thấy thuốc.", 404);
        }

        var batches = await repo.GetBatchesAsync(
            medicationId, ct);

        var today = Today;

        var result = batches
            .Select(b => MapBatch(b, today))
            .OrderBy(x => x.ExpiryDate == null)
            .ThenBy(x => x.ExpiryDate)
            .ThenBy(x => x.ReceivedAt)
            .ThenBy(x => x.Id)
            .ToList();

        return ApiResponse<List<MedicationBatchDto>>.Ok(
            result,
            "Lấy danh sách lô thuốc thành công.");
    }

    // =====================================================
    // GET STOCK ALERTS
    // =====================================================

    public async Task<ApiResponse<List<MedicationStockAlertDto>>>
        GetAlertsAsync(
            int adminUserId,
            CancellationToken ct = default)
    {
        if (!await repo.IsActiveAdminAsync(adminUserId, ct))
        {
            return ApiResponse<List<MedicationStockAlertDto>>.Fail(
                "Bạn không có quyền xem cảnh báo kho.", 403);
        }

        var medications = await repo.GetAlertMedicationsAsync(ct);

        var today = Today;

        var result = medications
            .Select(m => MapAlert(m, today))
            .Where(x => x.AlertLevel != "Normal")
            .OrderBy(AlertPriority)
            .ThenBy(x => x.UsableAvailableStock)
            .ThenBy(x => x.MedicationName)
            .ToList();

        return ApiResponse<List<MedicationStockAlertDto>>.Ok(
            result,
            "Lấy cảnh báo tồn kho và hạn sử dụng thành công.");
    }

    // =====================================================
    // VALIDATE STOCK DOCUMENT
    // =====================================================

    private static string? ValidateDocument(
        PostStockDocumentDto dto,
        DateOnly today)
    {
        if (dto is null ||
            dto.RequestId == Guid.Empty ||
            dto.Type is not (
                MedicationStockDocumentType.Import or
                MedicationStockDocumentType.Export) ||
            dto.Lines is null ||
            dto.Lines.Count == 0)
        {
            return "Thông tin phiếu nhập/xuất không hợp lệ.";
        }

        if (dto.Notes?.Trim().Length > 500)
        {
            return "Ghi chú không được vượt quá 500 ký tự.";
        }

        if (dto.Lines.Any(x => x is null))
        {
            return "Phiếu kho có dòng thuốc không hợp lệ.";
        }

        if (dto.Type == MedicationStockDocumentType.Export &&
            string.IsNullOrWhiteSpace(dto.Notes))
        {
            return "Phiếu xuất thủ công phải ghi rõ lý do.";
        }

        var ids = dto.Lines
            .Select(l => l.MedicationId)
            .ToList();

        if (ids.Distinct().Count() != ids.Count)
        {
            return "Một loại thuốc chỉ được xuất hiện " +
                   "một lần trong cùng phiếu.";
        }

        foreach (var line in dto.Lines)
        {
            if (line.MedicationId <= 0 ||
                line.Quantity <= 0 ||
                line.UnitCost is < 0m or > 1000000000m)
            {
                return "Thuốc, số lượng hoặc đơn giá không hợp lệ.";
            }

            if (line.Batches is null)
            {
                return "Danh sách lô thuốc không hợp lệ.";
            }

            if (dto.Type == MedicationStockDocumentType.Import)
            {
                if (string.IsNullOrWhiteSpace(line.BatchNumber))
                {
                    return $"Thuốc ID {line.MedicationId} chưa nhập mã lô.";
                }

                if (line.BatchNumber.Trim().Length > 100)
                {
                    return "Mã lô không được vượt quá 100 ký tự.";
                }

                if (!line.ExpiryDate.HasValue)
                {
                    return $"Thuốc ID {line.MedicationId} chưa nhập hạn sử dụng.";
                }

                if (line.ExpiryDate.Value < today)
                {
                    return $"Lô {line.BatchNumber} đã hết hạn. " +
                           "Không được nhập kho.";
                }

                if (line.Batches.Count > 0)
                {
                    return "Phiếu nhập không được chứa danh sách lô xuất.";
                }
            }
            else
            {
                if (line.UnitCost.HasValue)
                {
                    return "Phiếu xuất không nhận đơn giá nhập.";
                }

                if (!string.IsNullOrWhiteSpace(line.BatchNumber) ||
                    line.ExpiryDate.HasValue)
                {
                    return "Phiếu xuất phải chọn lô thuốc " +
                           "đã tồn tại trong hệ thống.";
                }

                if (line.Batches.Count == 0)
                {
                    return $"Thuốc ID {line.MedicationId} chưa chọn lô xuất.";
                }

                if (line.Batches.Any(b =>
                    b is null ||
                    b.BatchId <= 0 ||
                    b.Quantity <= 0))
                {
                    return "Thông tin lô xuất không hợp lệ.";
                }

                var batchIds = line.Batches
                    .Select(b => b.BatchId)
                    .ToList();

                if (batchIds.Distinct().Count() != batchIds.Count)
                {
                    return "Không được chọn trùng một lô " +
                           "trong cùng dòng phiếu.";
                }

                var totalQuantity = line.Batches.Sum(
                    b => (long)b.Quantity);

                if (totalQuantity != line.Quantity)
                {
                    return "Tổng số lượng các lô xuất " +
                           "không khớp số lượng trên phiếu.";
                }
            }
        }

        return null;
    }

    // =====================================================
    // POST STOCK DOCUMENT
    // =====================================================

    public async Task<ApiResponse<StockDocumentDto>>
        PostAsync(
            int adminUserId,
            PostStockDocumentDto dto,
            CancellationToken ct = default)
    {
        var validationError = ValidateDocument(dto, Today);

        if (validationError is not null)
        {
            return ApiResponse<StockDocumentDto>.Fail(
                validationError, 400);
        }

        var ids = dto.Lines
            .Select(l => l.MedicationId)
            .ToList();

        try
        {
            return await repo.InTransactionAsync(
                async token =>
                {
                    if (!await repo.IsActiveAdminAsync(
                        adminUserId, token))
                    {
                        return ApiResponse<StockDocumentDto>.Fail(
                            "Chỉ Admin được lập phiếu nhập/xuất.", 403);
                    }

                    var currentError = ValidateDocument(dto, Today);

                    if (currentError is not null)
                    {
                        return ApiResponse<StockDocumentDto>.Fail(
                            currentError, 400);
                    }

                    var existing = await repo.GetByRequestIdAsync(
                        dto.RequestId, token);

                    if (existing is not null)
                    {
                        return ApiResponse<StockDocumentDto>.Fail(
                            $"Yêu cầu này đã tạo phiếu #{existing.Id}. " +
                            "Không ghi sổ lại.", 409);
                    }

                    var medications = await repo.GetMedicationsByIdsAsync(
                        ids, token);

                    if (medications.Count != ids.Count)
                    {
                        return ApiResponse<StockDocumentDto>.Fail(
                            "Một hoặc nhiều thuốc không tồn tại.", 404);
                    }

                    if (medications.Any(m => !m.IsActive))
                    {
                        return ApiResponse<StockDocumentDto>.Fail(
                            "Phiếu có thuốc đã ngừng hoạt động.", 409);
                    }

                    var medicineMap = medications.ToDictionary(m => m.Id);

                    var document = new MedicationStockDocument
                    {
                        RequestId = dto.RequestId,
                        Type = dto.Type,
                        Source = MedicationStockSource.Manual,
                        CreatedByUserId = adminUserId,
                        PrescriptionId = null,
                        PostedAt = DateTime.UtcNow,
                        Notes = dto.Notes?.Trim()
                    };

                    foreach (var input in dto.Lines
                        .OrderBy(l => l.MedicationId))
                    {
                        var medication = medicineMap[input.MedicationId];

                        var line = new MedicationStockDocumentLine
                        {
                            MedicationId = input.MedicationId,
                            Quantity = input.Quantity,

                            UnitCost =
                                dto.Type == MedicationStockDocumentType.Import
                                    ? input.UnitCost
                                    : null
                        };

                        bool updated;

                        if (dto.Type == MedicationStockDocumentType.Import)
                        {
                            updated = await repo.TryImportBatchAsync(
                                line,
                                input.BatchNumber!.Trim(),
                                input.ExpiryDate!.Value,
                                token);

                            if (!updated)
                            {
                                throw new StockPostingConflictException(
                                    $"Không thể nhập thuốc {medication.Name}. " +
                                    "Vui lòng kiểm tra mã lô, hạn sử dụng " +
                                    "hoặc dữ liệu tồn kho.");
                            }
                        }
                        else
                        {
                            var selections = input.Batches
                                .Select(b => new StockBatchSelection(
                                    b.BatchId,
                                    b.Quantity))
                                .ToList();

                            updated = await repo.TryExportBatchesAsync(
                                line, selections, token);

                            if (!updated)
                            {
                                throw new StockPostingConflictException(
                                    $"Không thể xuất thuốc {medication.Name}. " +
                                    "Lô thuốc không hợp lệ, tồn kho không đủ " +
                                    "hoặc ảnh hưởng số lượng đã giữ chỗ.");
                            }
                        }

                        document.Lines.Add(line);
                    }

                    await repo.AddDocumentAsync(document, token);
                    await repo.SaveChangesAsync(token);

                    await cache.RemoveAsync(MedicationsCacheKey);

                    var saved = await repo.GetByRequestIdAsync(
                        dto.RequestId, token);

                    if (saved is null)
                    {
                        throw new InvalidOperationException(
                            "Không tải lại được phiếu kho vừa tạo.");
                    }

                    return ApiResponse<StockDocumentDto>.Ok(
                        Map(saved),
                        dto.Type == MedicationStockDocumentType.Import
                            ? "Nhập kho theo lô thành công."
                            : "Xuất kho theo lô thành công.");
                },
                ct);
        }
        catch (StockPostingConflictException ex)
        {
            return ApiResponse<StockDocumentDto>.Fail(ex.Message, 409);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ApiResponse<StockDocumentDto>.Fail(
                "Tồn kho hoặc lô thuốc vừa thay đổi. " +
                "Vui lòng tải lại dữ liệu.", 409);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sql &&
                  sql.Number is 2601 or 2627)
        {
            return ApiResponse<StockDocumentDto>.Fail(
                "Phiếu kho đã được ghi nhận hoặc bị trùng dữ liệu.", 409);
        }
        catch (SqlException ex)
            when (ex.Number is 1205 or 2601 or 2627)
        {
            return ApiResponse<StockDocumentDto>.Fail(
                "Có giao dịch kho khác đang xử lý. " +
                "Vui lòng tải lại và kiểm tra lịch sử phiếu.", 409);
        }
    }

    // =====================================================
    // UPDATE STOCK THRESHOLD
    // =====================================================

    public async Task<ApiResponse<int>>
        UpdateThresholdAsync(
            int adminUserId,
            int medicationId,
            UpdateStockThresholdDto dto,
            CancellationToken ct = default)
    {
        if (medicationId <= 0 ||
            dto is null ||
            dto.Threshold < 0)
        {
            return ApiResponse<int>.Fail(
                "Ngưỡng cảnh báo hoặc mã thuốc không hợp lệ.", 400);
        }

        if (!await repo.IsActiveAdminAsync(adminUserId, ct))
        {
            return ApiResponse<int>.Fail(
                "Chỉ Admin được thay đổi ngưỡng cảnh báo.", 403);
        }

        var updated = await repo.TryUpdateThresholdAsync(
            medicationId, dto.Threshold, ct);

        if (!updated)
        {
            return ApiResponse<int>.Fail(
                "Không tìm thấy thuốc.", 404);
        }

        await cache.RemoveAsync(MedicationsCacheKey);

        return ApiResponse<int>.Ok(
            dto.Threshold,
            "Cập nhật ngưỡng cảnh báo thành công.");
    }

    // =====================================================
    // MAP STOCKTAKE
    // =====================================================

    private static MedicationStocktakeDto MapStocktake(
        MedicationStocktake item)
    {
        var allocatedLong = item.Allocations.Sum(
            x => (long)x.Quantity);

        var allocated = checked((int)allocatedLong);
        var singleSnapshot = item.BatchSnapshots.Count == 1
            ? item.BatchSnapshots.Single()
            : null;

        return new MedicationStocktakeDto
        {
            Id = item.Id,
            RequestId = item.RequestId,
            MedicationId = item.MedicationId,
            MedicationName = item.Medication?.Name ?? "",
            Unit = item.Medication?.Unit ?? "",
            SourceBatchId = singleSnapshot?.SourceBatchId ?? 0,
            SourceBatchNumber = singleSnapshot?.SourceBatch?.BatchNumber,
            SourceBatchStockAtCount = singleSnapshot?.StockAtCount,
            IsAggregateStocktake =
                singleSnapshot is null ||
                item.SystemStock != singleSnapshot.StockAtCount,
            SystemStock = item.SystemStock,
            PhysicalStock = item.PhysicalStock,
            Difference = item.Difference,
            Status = item.Status,
            CountedByUserId = item.CountedByUserId,
            CountedByUsername = item.CountedByUser?.Username,

            CountedAtUtc = DateTime.SpecifyKind(
                item.CountedAtUtc,
                DateTimeKind.Utc),

            Notes = item.Notes,
            AllocatedQuantity = allocated,

            RemainingUnverifiedQuantity =
                item.Status == MedicationStocktakeStatus.Allocated
                    ? 0
                    : Math.Max(0, item.UnverifiedStock - allocated),

            Allocations = item.Allocations
                .OrderBy(x => x.CreatedAtUtc)
                .ThenBy(x => x.Id)
                .Select(x => new MedicationStocktakeAllocationDto
                {
                    Id = x.Id,
                    SourceBatchId = x.SourceBatchId,
                    SourceBatchNumber = x.SourceBatch?.BatchNumber,
                    SourceExpiryDate = x.SourceBatch?.ExpiryDate,
                    TargetBatchId = x.TargetBatchId,
                    TargetBatchNumber = x.TargetBatch?.BatchNumber ?? "",
                    TargetExpiryDate = x.TargetBatch?.ExpiryDate ?? default,
                    Quantity = x.Quantity,
                    CreatedByUserId = x.CreatedByUserId,

                    CreatedAtUtc = DateTime.SpecifyKind(
                        x.CreatedAtUtc,
                        DateTimeKind.Utc)
                })
                .ToList()
        };
    }

    // =====================================================
    // VALIDATE STOCKTAKE SNAPSHOTS
    // =====================================================

    private static bool HasValidStocktakeSnapshots(
        MedicationStocktake stocktake)
    {
        if (stocktake.UnverifiedStock < 0 ||
            stocktake.BatchSnapshots is null)
        {
            return false;
        }

        if (stocktake.BatchSnapshots.Any(x =>
            x.SourceBatchId <= 0 ||
            x.StockAtCount <= 0))
        {
            return false;
        }

        var duplicateSourceIds = stocktake.BatchSnapshots
            .GroupBy(x => x.SourceBatchId)
            .Any(g => g.Count() > 1);

        if (duplicateSourceIds)
        {
            return false;
        }

        var snapshotTotal = stocktake.BatchSnapshots.Sum(
            x => (long)x.StockAtCount);

        return snapshotTotal == stocktake.UnverifiedStock;
    }

    public async Task<ApiResponse<MedicationStocktakeDto>>
        VerifyUnverifiedBatchAsync(
            int adminUserId,
            VerifyUnverifiedMedicationBatchDto dto,
            CancellationToken ct = default)
    {
        var today = Today;

        if (dto is null ||
            dto.RequestId == Guid.Empty ||
            dto.MedicationId <= 0 ||
            dto.SourceBatchId <= 0 ||
            dto.ActualQuantity < 0 ||
            dto.Batches is null ||
            dto.Batches.Any(batch =>
                batch is null ||
                string.IsNullOrWhiteSpace(batch.BatchNumber) ||
                batch.BatchNumber.Trim().Length > 100 ||
                batch.ExpiryDate <= today ||
                batch.Quantity <= 0) ||
            dto.Notes?.Trim().Length > 500)
        {
            return ApiResponse<MedicationStocktakeDto>.Fail(
                "Thông tin xác minh lô thuốc không hợp lệ.");
        }

        var verifiedBatches = dto.Batches
            .Select(batch => new
            {
                BatchNumber = batch.BatchNumber.Trim(),
                batch.ExpiryDate,
                batch.Quantity
            })
            .ToList();

        if (verifiedBatches
            .GroupBy(batch =>
                batch.BatchNumber,
                StringComparer.OrdinalIgnoreCase)
            .Any(group => group.Count() > 1))
        {
            return ApiResponse<MedicationStocktakeDto>.Fail(
                "Không thể nhập trùng số lô nhà sản xuất.");
        }

        var countedQuantity = verifiedBatches.Sum(
            batch => (long)batch.Quantity);

        if (countedQuantity != dto.ActualQuantity ||
            (dto.ActualQuantity == 0 && verifiedBatches.Count > 0) ||
            (dto.ActualQuantity > 0 && verifiedBatches.Count == 0))
        {
            return ApiResponse<MedicationStocktakeDto>.Fail(
                "Tổng số lượng các lô đã xác minh phải bằng " +
                "số lượng kiểm đếm.");
        }

        try
        {
            return await repo.InTransactionAsync(
                async token =>
                {
                    if (!await repo.IsActiveAdminAsync(
                        adminUserId, token))
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Chỉ Admin được xác minh lô thuốc.", 403);
                    }

                    var existing =
                        await repo.GetStocktakeByRequestIdAsync(
                            dto.RequestId, token);

                    if (existing is not null)
                    {
                        var sameRequest =
                            existing.MedicationId == dto.MedicationId &&
                            existing.PhysicalStock == dto.ActualQuantity &&
                            existing.BatchSnapshots.Count == 1 &&
                            existing.BatchSnapshots.First().SourceBatchId ==
                                dto.SourceBatchId &&
                            existing.Allocations.Count ==
                                verifiedBatches.Count &&
                            existing.Allocations.All(allocation =>
                                verifiedBatches.Any(batch =>
                                    allocation.TargetBatch?.BatchNumber ==
                                        batch.BatchNumber &&
                                    allocation.TargetBatch?.ExpiryDate ==
                                        batch.ExpiryDate &&
                                    allocation.Quantity == batch.Quantity));

                        return sameRequest
                            ? ApiResponse<MedicationStocktakeDto>.Ok(
                                MapStocktake(existing),
                                "Lô thuốc đã được xác minh.")
                            : ApiResponse<MedicationStocktakeDto>.Fail(
                                "RequestId đã được sử dụng cho thao tác khác.",
                                409);
                    }

                    var medication =
                        await repo.GetMedicationForStocktakeAsync(
                            dto.MedicationId, token);

                    if (medication is null)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Không tìm thấy thuốc.", 404);
                    }

                    if (!medication.IsActive)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Thuốc đã ngừng hoạt động.", 409);
                    }

                    var medicationBatches =
                        medication.Batches.ToList();

                    var source = medicationBatches.FirstOrDefault(
                        batch => batch.Id == dto.SourceBatchId);

                    if (source is null || source.Stock <= 0)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Không tìm thấy lô nguồn còn tồn.", 404);
                    }

                    if (GetExpiryStatus(source, today) != Unverified)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Lô nguồn đã có mã lô và hạn sử dụng.",
                            409);
                    }

                    var totalBatchStock = medicationBatches.Sum(
                        batch => (long)batch.Stock);

                    if (medicationBatches.Any(batch => batch.Stock < 0) ||
                        totalBatchStock != medication.Stock ||
                        medication.ReservedStock < 0 ||
                        medication.ReservedStock > medication.Stock)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Dữ liệu tồn kho không nhất quán. " +
                            "Không thể xác minh lô.", 409);
                    }

                    var adjustedStock =
                        (long)medication.Stock -
                        source.Stock +
                        dto.ActualQuantity;

                    if (adjustedStock < 0 ||
                        adjustedStock > int.MaxValue ||
                        medication.ReservedStock > adjustedStock)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Số lượng kiểm đếm làm tồn kho thấp hơn " +
                            "số lượng đã giữ hoặc vượt giới hạn.",
                            409);
                    }

                    var otherUsableStock = medicationBatches
                        .Where(batch =>
                            batch.Id != source.Id &&
                            batch.Stock > 0 &&
                            GetExpiryStatus(batch, today) is
                                Valid or ExpiringSoon)
                        .Sum(batch => (long)batch.Stock);

                    if (otherUsableStock + dto.ActualQuantity <
                        medication.ReservedStock)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Tồn kho hợp lệ sau kiểm kê không đủ " +
                            "đáp ứng số lượng đã giữ cho đơn thuốc.",
                            409);
                    }

                    var targetBatches = new List<MedicationBatch?>(
                        verifiedBatches.Count);

                    foreach (var verifiedBatch in verifiedBatches)
                    {
                        var matchingBatches = medicationBatches
                            .Where(batch =>
                                batch.Id != source.Id &&
                                !string.IsNullOrWhiteSpace(
                                    batch.BatchNumber) &&
                                string.Equals(
                                    batch.BatchNumber.Trim(),
                                    verifiedBatch.BatchNumber,
                                    StringComparison.OrdinalIgnoreCase))
                            .ToList();

                        if (matchingBatches.Count > 1)
                        {
                            return ApiResponse<MedicationStocktakeDto>.Fail(
                                $"Số lô {verifiedBatch.BatchNumber} đã có " +
                                "nhiều bản ghi trong kho. Cần xử lý dữ liệu " +
                                "trước khi xác minh.", 409);
                        }

                        var target = matchingBatches.SingleOrDefault();

                        if (target is not null &&
                            !target.ExpiryDate.HasValue)
                        {
                            return ApiResponse<MedicationStocktakeDto>.Fail(
                                $"Số lô {verifiedBatch.BatchNumber} " +
                                "đã tồn tại nhưng chưa được xác minh.", 409);
                        }

                        if (target is not null &&
                            target.ExpiryDate.Value !=
                            verifiedBatch.ExpiryDate)
                        {
                            return ApiResponse<MedicationStocktakeDto>.Fail(
                                $"Số lô {verifiedBatch.BatchNumber} đã " +
                                "tồn tại với hạn sử dụng khác.", 409);
                        }

                        if (target is not null &&
                            target.Stock >
                            int.MaxValue - verifiedBatch.Quantity)
                        {
                            return ApiResponse<MedicationStocktakeDto>.Fail(
                                "Số lượng lô vượt giới hạn cho phép.");
                        }

                        targetBatches.Add(target);
                    }

                    var sourceStock = source.Stock;
                    var now = DateTime.UtcNow;
                    var stocktake = new MedicationStocktake
                    {
                        RequestId = dto.RequestId,
                        MedicationId = medication.Id,
                        SystemStock = sourceStock,
                        PhysicalStock = dto.ActualQuantity,
                        Difference = dto.ActualQuantity - sourceStock,
                        UnverifiedStock = sourceStock,
                        Status = MedicationStocktakeStatus.Allocated,
                        CountedByUserId = adminUserId,
                        CountedAtUtc = now,
                        Notes = dto.Notes?.Trim(),
                        BatchSnapshots =
                        [
                            new MedicationStocktakeBatchSnapshot
                            {
                                SourceBatch = source,
                                StockAtCount = sourceStock
                            }
                        ]
                    };

                    source.Stock = 0;
                    medication.Stock = (int)adjustedStock;

                    for (var index = 0;
                         index < verifiedBatches.Count;
                         index++)
                    {
                        var verifiedBatch = verifiedBatches[index];
                        var target = targetBatches[index];

                        if (target is not null)
                        {
                            target.Stock += verifiedBatch.Quantity;
                        }
                        else
                        {
                            target = new MedicationBatch
                            {
                                MedicationId = medication.Id,
                                BatchNumber = verifiedBatch.BatchNumber,
                                ExpiryDate = verifiedBatch.ExpiryDate,
                                Stock = verifiedBatch.Quantity,
                                ReceivedAt = now
                            };

                            await repo.AddMedicationBatchAsync(
                                target, token);
                        }

                        stocktake.Allocations.Add(
                            new MedicationStocktakeAllocation
                            {
                                Stocktake = stocktake,
                                SourceBatch = source,
                                TargetBatch = target,
                                Quantity = verifiedBatch.Quantity,
                                CreatedByUserId = adminUserId,
                                CreatedAtUtc = now,
                                RequestId = Guid.NewGuid(),
                                Notes = dto.Notes?.Trim()
                            });
                    }

                    await repo.AddStocktakeAsync(stocktake, token);
                    await repo.SaveChangesAsync(token);

                    await cache.RemoveAsync(MedicationsCacheKey);

                    var saved = await repo.GetStocktakeByIdAsync(
                        stocktake.Id, token);

                    if (saved is null)
                    {
                        throw new InvalidOperationException(
                            "Không tải lại được lịch sử xác minh lô.");
                    }

                    return ApiResponse<MedicationStocktakeDto>.Ok(
                        MapStocktake(saved),
                        "Đã xác minh lô và đồng bộ tồn kho.");
                },
                ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ApiResponse<MedicationStocktakeDto>.Fail(
                "Tồn kho vừa thay đổi. Vui lòng tải lại dữ liệu.",
                409);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sql &&
                  sql.Number is 2601 or 2627)
        {
            return ApiResponse<MedicationStocktakeDto>.Fail(
                "Thao tác kiểm kê đã được ghi nhận.", 409);
        }
    }

    // =====================================================
    // CREATE STOCKTAKE
    // =====================================================

    public async Task<ApiResponse<MedicationStocktakeDto>>
        CreateStocktakeAsync(
            int adminUserId,
            CreateMedicationStocktakeDto dto,
            CancellationToken ct = default)
    {
        if (dto is null ||
            dto.RequestId == Guid.Empty ||
            dto.MedicationId <= 0 ||
            dto.PhysicalStock < 0 ||
            dto.Notes?.Trim().Length > 500)
        {
            return ApiResponse<MedicationStocktakeDto>.Fail(
                "Thông tin kiểm kê không hợp lệ.");
        }

        try
        {
            return await repo.InTransactionAsync(
                async token =>
                {
                    if (!await repo.IsActiveAdminAsync(
                        adminUserId, token))
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Chỉ Admin được thực hiện kiểm kê.", 403);
                    }

                    var existing =
                        await repo.GetStocktakeByRequestIdAsync(
                            dto.RequestId, token);

                    if (existing is not null)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            $"Yêu cầu đã tạo phiếu kiểm kê #{existing.Id}.",
                            409);
                    }

                    var medication =
                        await repo.GetMedicationForStocktakeAsync(
                            dto.MedicationId, token);

                    if (medication is null)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Không tìm thấy thuốc.", 404);
                    }

                    if (!medication.IsActive)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Thuốc đã ngừng hoạt động.", 409);
                    }

                    var batches = medication.Batches.ToList();

                    var totalBatchStock = batches.Sum(
                        x => (long)x.Stock);

                    if (batches.Any(x => x.Stock < 0) ||
                        totalBatchStock != medication.Stock ||
                        medication.ReservedStock < 0 ||
                        medication.ReservedStock > medication.Stock)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Dữ liệu tồn kho hiện tại không nhất quán. " +
                            "Không thể tạo phiếu kiểm kê.", 409);
                    }

                    var unverifiedBatches = batches
                        .Where(x =>
                            x.Stock > 0 &&
                            (string.IsNullOrWhiteSpace(x.BatchNumber) ||
                             !x.ExpiryDate.HasValue))
                        .ToList();

                    var unverifiedStock = unverifiedBatches.Sum(
                        x => (long)x.Stock);

                    if (unverifiedStock > int.MaxValue)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Số lượng tồn chưa xác minh vượt giới hạn.");
                    }

                    var difference =
                        dto.PhysicalStock - medication.Stock;

                    var status = difference != 0
                        ? MedicationStocktakeStatus.Discrepancy
                        : unverifiedStock > 0
                            ? MedicationStocktakeStatus.ReadyForAllocation
                            : MedicationStocktakeStatus.Allocated;

                    var stocktake = new MedicationStocktake
                    {
                        RequestId = dto.RequestId,
                        MedicationId = medication.Id,
                        SystemStock = medication.Stock,
                        PhysicalStock = dto.PhysicalStock,
                        Difference = difference,
                        UnverifiedStock = (int)unverifiedStock,
                        Status = status,
                        CountedByUserId = adminUserId,
                        CountedAtUtc = DateTime.UtcNow,
                        Notes = dto.Notes?.Trim(),

                        BatchSnapshots = unverifiedBatches
                            .Select(batch =>
                                new MedicationStocktakeBatchSnapshot
                                {
                                    SourceBatchId = batch.Id,
                                    StockAtCount = batch.Stock
                                })
                            .ToList()
                    };

                    if (!HasValidStocktakeSnapshots(stocktake))
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Dữ liệu snapshot tồn kho không nhất quán.",
                            409);
                    }

                    await repo.AddStocktakeAsync(stocktake, token);
                    await repo.SaveChangesAsync(token);

                    var saved = await repo.GetStocktakeByIdAsync(
                        stocktake.Id, token);

                    if (saved is null)
                    {
                        throw new InvalidOperationException(
                            "Không tải lại được phiếu kiểm kê.");
                    }

                    return ApiResponse<MedicationStocktakeDto>.Ok(
                        MapStocktake(saved),
                        difference == 0
                            ? "Kiểm kê thành công."
                            : "Đã lưu phiếu kiểm kê có chênh lệch. " +
                              "Cần xử lý chênh lệch trước khi phân bổ.");
                },
                ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ApiResponse<MedicationStocktakeDto>.Fail(
                "Tồn kho vừa thay đổi. Vui lòng tải lại dữ liệu.", 409);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sql &&
                  sql.Number is 2601 or 2627)
        {
            return ApiResponse<MedicationStocktakeDto>.Fail(
                "Yêu cầu kiểm kê đã được ghi nhận.", 409);
        }
    }

    // =====================================================
    // GET STOCKTAKES
    // =====================================================

    public async Task<ApiResponse<List<MedicationStocktakeDto>>>
        GetStocktakesAsync(
            int adminUserId,
            int medicationId,
            CancellationToken ct = default)
    {
        if (!await repo.IsActiveAdminAsync(adminUserId, ct))
        {
            return ApiResponse<List<MedicationStocktakeDto>>.Fail(
                "Chỉ Admin được xem lịch sử kiểm kê.", 403);
        }

        if (medicationId <= 0)
        {
            return ApiResponse<List<MedicationStocktakeDto>>.Fail(
                "Mã thuốc không hợp lệ.");
        }

        var medication = await repo.GetMedicationsByIdsAsync(
            new[] { medicationId }, ct);

        if (medication.Count == 0)
        {
            return ApiResponse<List<MedicationStocktakeDto>>.Fail(
                "Không tìm thấy thuốc.", 404);
        }

        var items = await repo.GetStocktakesByMedicationIdAsync(
            medicationId, ct);

        return ApiResponse<List<MedicationStocktakeDto>>.Ok(
            items.Select(MapStocktake).ToList(),
            "Lấy lịch sử kiểm kê thành công.");
    }

    // =====================================================
    // GET STOCKTAKE DETAIL
    // =====================================================

    public async Task<ApiResponse<MedicationStocktakeDto>>
        GetStocktakeByIdAsync(
            int adminUserId,
            int stocktakeId,
            CancellationToken ct = default)
    {
        if (!await repo.IsActiveAdminAsync(adminUserId, ct))
        {
            return ApiResponse<MedicationStocktakeDto>.Fail(
                "Chỉ Admin được xem chi tiết kiểm kê.", 403);
        }

        if (stocktakeId <= 0)
        {
            return ApiResponse<MedicationStocktakeDto>.Fail(
                "Mã phiếu kiểm kê không hợp lệ.");
        }

        var item = await repo.GetStocktakeByIdAsync(
            stocktakeId, ct);

        if (item is null)
        {
            return ApiResponse<MedicationStocktakeDto>.Fail(
                "Không tìm thấy phiếu kiểm kê.", 404);
        }

        return ApiResponse<MedicationStocktakeDto>.Ok(
            MapStocktake(item),
            "Lấy chi tiết kiểm kê thành công.");
    }

    // =====================================================
    // ALLOCATE UNVERIFIED STOCK
    // =====================================================

    public async Task<ApiResponse<MedicationStocktakeDto>>
        AllocateStocktakeAsync(
            int adminUserId,
            int stocktakeId,
            AllocateMedicationStocktakeDto dto,
            CancellationToken ct = default)
    {
        var today = Today;

        if (dto is null ||
            stocktakeId <= 0 ||
            dto.RequestId == Guid.Empty ||
            dto.SourceBatchId <= 0 ||
            dto.Quantity <= 0 ||
            string.IsNullOrWhiteSpace(dto.TargetBatchNumber) ||
            dto.TargetBatchNumber.Trim().Length > 100 ||
            dto.TargetExpiryDate < today ||
            dto.Notes?.Trim().Length > 500)
        {
            return ApiResponse<MedicationStocktakeDto>.Fail(
                "Thông tin phân bổ lô thuốc không hợp lệ.");
        }

        try
        {
            return await repo.InTransactionAsync(
                async token =>
                {
                    if (!await repo.IsActiveAdminAsync(
                        adminUserId, token))
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Chỉ Admin được phân bổ lô thuốc.", 403);
                    }

                    // =============================================
                    // LOAD STOCKTAKE
                    // =============================================

                    var stocktake =
                        await repo.GetStocktakeByIdAsync(
                            stocktakeId, token);

                    if (stocktake is null)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Không tìm thấy phiếu kiểm kê.", 404);
                    }

                    // =============================================
                    // GLOBAL REQUEST ID IDEMPOTENCY CHECK
                    // =============================================

                    var existingAllocation =
                        await repo.GetAllocationByRequestIdAsync(
                            dto.RequestId,
                            token);

                    if (existingAllocation is not null)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "RequestId phân bổ đã được sử dụng.", 409);
                    }

                    // Kiểm tra thêm trong collection hiện tại.
                    if (stocktake.Allocations.Any(
                        x => x.RequestId == dto.RequestId))
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Yêu cầu phân bổ này đã được xử lý.", 409);
                    }

                    // =============================================
                    // VALIDATE STOCKTAKE SNAPSHOTS
                    // =============================================

                    if (!HasValidStocktakeSnapshots(stocktake))
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Snapshot kiểm kê không hợp lệ hoặc không đầy đủ. " +
                            "Không thể phân bổ.", 409);
                    }

                    // =============================================
                    // CHECK PHYSICAL STOCKTAKE
                    // =============================================

                    if (stocktake.Difference != 0 ||
                        stocktake.PhysicalStock != stocktake.SystemStock)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Phiếu kiểm kê đang có chênh lệch. " +
                            "Không thể phân bổ lô thuốc.", 409);
                    }

                    if (stocktake.Status is
                        MedicationStocktakeStatus.Discrepancy or
                        MedicationStocktakeStatus.Allocated)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Phiếu kiểm kê không ở trạng thái cho phép phân bổ.",
                            409);
                    }

                    // =============================================
                    // LOAD MEDICATION
                    // =============================================

                    var medication =
                        await repo.GetMedicationForStocktakeAsync(
                            stocktake.MedicationId, token);

                    if (medication is null)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Không tìm thấy thuốc.", 404);
                    }

                    if (!medication.IsActive)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Thuốc đã ngừng hoạt động.", 409);
                    }

                    // =============================================
                    // ENSURE TOTAL STOCK UNCHANGED
                    // =============================================

                    if (medication.Stock != stocktake.SystemStock ||
                        medication.Stock != stocktake.PhysicalStock)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Tồn kho đã thay đổi sau thời điểm kiểm kê. " +
                            "Hãy tạo phiếu kiểm kê mới.", 409);
                    }

                    var batches = medication.Batches.ToList();

                    var currentBatchTotal = batches.Sum(
                        x => (long)x.Stock);

                    if (currentBatchTotal != medication.Stock ||
                        batches.Any(x => x.Stock < 0))
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Tổng tồn lô không khớp tồn thuốc. " +
                            "Không thể phân bổ.", 409);
                    }

                    if (medication.ReservedStock < 0 ||
                        medication.ReservedStock > medication.Stock)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Số lượng thuốc đã giữ không hợp lệ.", 409);
                    }

                    // =============================================
                    // CHECK USABLE STOCK AGAINST RESERVATIONS
                    // =============================================

                    var usableStock = batches
                        .Where(x =>
                            x.Stock > 0 &&
                            !string.IsNullOrWhiteSpace(x.BatchNumber) &&
                            x.ExpiryDate.HasValue &&
                            x.ExpiryDate.Value >= today)
                        .Sum(x => (long)x.Stock);

                    if (usableStock < medication.ReservedStock)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Tồn lô hợp lệ không đủ đáp ứng số lượng thuốc " +
                            "đã giữ cho đơn thuốc.", 409);
                    }

                    // =============================================
                    // FIND SOURCE BATCH
                    // =============================================

                    var source = batches.FirstOrDefault(
                        x => x.Id == dto.SourceBatchId);

                    if (source is null)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Không tìm thấy lô nguồn.", 404);
                    }

                    // =============================================
                    // SOURCE MUST EXIST IN ORIGINAL SNAPSHOT
                    // =============================================

                    var snapshot = stocktake.BatchSnapshots
                        .FirstOrDefault(
                            x => x.SourceBatchId == source.Id);

                    if (snapshot is null)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Lô nguồn không nằm trong danh sách lô " +
                            "chưa xác minh tại thời điểm kiểm kê.", 409);
                    }

                    if (snapshot.StockAtCount <= 0)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Số lượng snapshot của lô nguồn không hợp lệ.",
                            409);
                    }

                    // =============================================
                    // SOURCE MUST STILL BE UNVERIFIED
                    // =============================================

                    if (!string.IsNullOrWhiteSpace(source.BatchNumber) &&
                        source.ExpiryDate.HasValue)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Lô nguồn đã được xác minh, không thể phân bổ.",
                            409);
                    }

                    // =============================================
                    // CALCULATE PREVIOUS ALLOCATIONS FROM THIS SOURCE
                    // =============================================

                    var previousSourceAllocations = stocktake.Allocations
                        .Where(x => x.SourceBatchId == source.Id)
                        .Sum(x => (long)x.Quantity);

                    if (previousSourceAllocations < 0 ||
                        previousSourceAllocations > snapshot.StockAtCount)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Lịch sử phân bổ của lô nguồn không hợp lệ.",
                            409);
                    }

                    // Số lượng lô nguồn được phép còn lại
                    // = số lượng tại lúc kiểm kê - đã phân bổ trước đó.
                    var expectedSourceStock =
                        snapshot.StockAtCount - previousSourceAllocations;

                    // Nếu số lượng thực tế khác snapshot dự kiến,
                    // có giao dịch khác đã thay đổi lô nguồn.
                    if (expectedSourceStock < 0 ||
                        source.Stock != expectedSourceStock)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Số lượng lô nguồn đã thay đổi sau kiểm kê. " +
                            "Vui lòng tạo phiếu kiểm kê mới.", 409);
                    }

                    if (source.Stock < dto.Quantity)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Lô nguồn không đủ số lượng để phân bổ.", 409);
                    }

                    // Không cho phân bổ vượt snapshot riêng của lô nguồn.
                    if (previousSourceAllocations + dto.Quantity >
                        snapshot.StockAtCount)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Số lượng phân bổ vượt tồn ban đầu của lô nguồn.",
                            409);
                    }

                    // =============================================
                    // CHECK TOTAL ALLOCATION AGAINST STOCKTAKE
                    // =============================================

                    var alreadyAllocatedTotal = stocktake.Allocations
                        .Sum(x => (long)x.Quantity);

                    if (alreadyAllocatedTotal < 0 ||
                        alreadyAllocatedTotal + dto.Quantity >
                        stocktake.UnverifiedStock)
                    {
                        return ApiResponse<MedicationStocktakeDto>.Fail(
                            "Tổng số lượng phân bổ vượt tồn chưa xác minh " +
                            "được ghi nhận tại thời điểm kiểm kê.", 409);
                    }

                    // =============================================
                    // TRANSFER STOCK BETWEEN BATCHES
                    // =============================================

                    // Chỉ giảm tồn lô nguồn.
                    // Không thay đổi Medication.Stock.
                    // Không thay đổi Medication.ReservedStock.

                    source.Stock -= dto.Quantity;

                    var target = new MedicationBatch
                    {
                        MedicationId = medication.Id,
                        BatchNumber = dto.TargetBatchNumber.Trim(),
                        ExpiryDate = dto.TargetExpiryDate,
                        Stock = dto.Quantity,
                        ReceivedAt = DateTime.UtcNow
                    };

                    await repo.AddMedicationBatchAsync(target, token);

                    // Lưu target trước để lấy TargetBatchId.
                    await repo.SaveChangesAsync(token);

                    // =============================================
                    // CREATE ALLOCATION HISTORY
                    // =============================================

                    var allocation = new MedicationStocktakeAllocation
                    {
                        StocktakeId = stocktake.Id,
                        SourceBatchId = source.Id,
                        TargetBatchId = target.Id,
                        Quantity = dto.Quantity,
                        CreatedByUserId = adminUserId,
                        CreatedAtUtc = DateTime.UtcNow,
                        RequestId = dto.RequestId,
                        Notes = dto.Notes?.Trim()
                    };

                    await repo.AddStocktakeAllocationAsync(
                        allocation, token);

                    // =============================================
                    // UPDATE STOCKTAKE STATUS
                    // =============================================

                    var allocatedAfter =
                        alreadyAllocatedTotal + dto.Quantity;

                    stocktake.Status =
                        allocatedAfter == stocktake.UnverifiedStock
                            ? MedicationStocktakeStatus.Allocated
                            : MedicationStocktakeStatus.PartiallyAllocated;

                    await repo.SaveChangesAsync(token);

                    // =============================================
                    // RELOAD RESULT
                    // =============================================

                    var saved = await repo.GetStocktakeByIdAsync(
                        stocktake.Id, token);

                    if (saved is null)
                    {
                        throw new InvalidOperationException(
                            "Không tải lại được lịch sử phân bổ.");
                    }

                    return ApiResponse<MedicationStocktakeDto>.Ok(
                        MapStocktake(saved),
                        "Phân bổ lô thuốc thành công. " +
                        "Tổng tồn kho và số lượng đã giữ được bảo toàn.");
                },
                ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ApiResponse<MedicationStocktakeDto>.Fail(
                "Lô thuốc vừa được cập nhật bởi giao dịch khác. " +
                "Vui lòng tải lại dữ liệu.", 409);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sql &&
                  sql.Number is 2601 or 2627)
        {
            return ApiResponse<MedicationStocktakeDto>.Fail(
                "RequestId phân bổ đã được sử dụng hoặc dữ liệu " +
                "đã được ghi nhận bởi giao dịch khác.", 409);
        }
    }

    // =====================================================
    // CUSTOM EXCEPTION
    // =====================================================

    private sealed class StockPostingConflictException(
        string message)
        : Exception(message);
}
