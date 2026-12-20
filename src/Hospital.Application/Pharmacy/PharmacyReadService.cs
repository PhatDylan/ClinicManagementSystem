using Hospital.Application.Common;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;

namespace Hospital.Application.Pharmacy;

public sealed class PharmacistReadService(IPharmacyRepository pharmacy, IReportRepository reports)
{
    private static DateOnly Today =>
        DateOnly.FromDateTime(
            DateTimeOffset.UtcNow
                .ToOffset(TimeSpan.FromHours(7))
                .DateTime);

    private const int ExpiryWarningDays = 30;

    public async Task<ApiResponse<List<PharmacistInventoryDto>>>
        GetInventoryAsync(
            int userId,
            CancellationToken ct = default)
    {
        if (!await pharmacy.IsActivePharmacistAsync(userId, ct))
        {
            return ApiResponse<List<PharmacistInventoryDto>>.Fail(
                "Tài khoản dược sĩ không hợp lệ.", 403);
        }

        var medications =
            await pharmacy.GetMedicationsAsync(ct);

        var rows =
            await reports.GetMedicationStocksAsync(ct);

        var metadata = medications.ToDictionary(m => m.Id);

        var today = Today;

        var result = new List<PharmacistInventoryDto>();

        foreach (var row in rows)
        {
            metadata.TryGetValue(row.Id, out var med);

            var mismatch =
                row.Stock < 0 ||
                row.ReservedStock < 0 ||
                row.ReservedStock > row.Stock ||
                row.Batches.Any(b => b.Stock < 0) ||
                row.Batches.Sum(b => (long)b.Stock) != row.Stock;

            var batches = row.Batches
                .Where(b => b.Stock > 0)
                .Select(b =>
                {
                    var status =
                        string.IsNullOrWhiteSpace(b.BatchNumber) ||
                        !b.ExpiryDate.HasValue

                            ? "Unverified"

                            : b.ExpiryDate.Value < today

                                ? "Expired"

                                : b.ExpiryDate.Value <=
                                    today.AddDays(ExpiryWarningDays)

                                    ? "ExpiringSoon"

                                    : "Valid";

                    return new PharmacistInventoryBatchDto
                    {
                        Id = b.Id,

                        BatchNumber = b.BatchNumber,

                        ExpiryDate = b.ExpiryDate,

                        Stock = b.Stock,

                        ExpiryStatus = status,

                        IsUsable =
                            status is "Valid" or "ExpiringSoon"
                    };
                })
                .OrderBy(b => b.ExpiryDate == null)
                .ThenBy(b => b.ExpiryDate)
                .ThenBy(b => b.Id)
                .ToList();

            var usableStock = batches
                .Where(b => b.IsUsable)
                .Sum(b => (long)b.Stock);

            result.Add(new PharmacistInventoryDto
            {
                Id = row.Id,

                Name = row.Name,

                Unit = row.Unit,

                Description = med?.Description,

                Stock = row.Stock,

                ReservedStock = row.ReservedStock,

                UsableStock = usableStock,

                UsableAvailableStock = mismatch

                    ? 0

                    : Math.Max(
                        0L,
                        usableStock - row.ReservedStock),

                ReservationShortage = Math.Max(
                    0L,
                    row.ReservedStock - usableStock),

                HasStockMismatch = mismatch,

                ExpiringSoonBatchCount = batches.Count(
                    b => b.ExpiryStatus == "ExpiringSoon"),

                ExpiredBatchCount = batches.Count(
                    b => b.ExpiryStatus == "Expired"),

                UnverifiedBatchCount = batches.Count(
                    b => b.ExpiryStatus == "Unverified"),

                Batches = batches
            });
        }

        return ApiResponse<List<PharmacistInventoryDto>>.Ok(
            result.OrderBy(m => m.Name).ToList(),
            "Lấy tồn kho dược sĩ thành công.");
    }

    // Xác minh đơn đã cấp phát bằng dữ liệu Backend.
    // Không suy diễn từ việc đơn biến mất khỏi danh sách pending.

    public async Task<ApiResponse<bool>> GetDispensedAsync(
        int userId,
        int prescriptionId,
        CancellationToken ct = default)
    {
        if (!await pharmacy.IsActivePharmacistAsync(userId, ct))
        {
            return ApiResponse<bool>.Fail(
                "Tài khoản dược sĩ không hợp lệ.", 403);
        }

        var prescription =
            await pharmacy.GetPrescriptionAsync(
                prescriptionId, ct);

        if (prescription is null)
        {
            return ApiResponse<bool>.Fail(
                "Không tìm thấy đơn thuốc.", 404);
        }

        if (prescription.Status != PrescriptionStatus.Confirmed ||

            prescription.MedicalRecord.Status !=
                MedicalRecordStatus.Completed ||

            prescription.MedicalRecord.Appointment.Status !=
                AppointmentStatus.Completed)
        {
            return ApiResponse<bool>.Fail(
                "Đơn thuốc chưa đủ điều kiện truy cập.", 409);
        }

        var dispensed =
            await pharmacy.HasDispensationsAsync(
                prescriptionId, ct);

        return ApiResponse<bool>.Ok(dispensed);
    }
}

// =====================================================
// INVENTORY DTO
// =====================================================

public sealed class PharmacistInventoryDto
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string Unit { get; set; } = "";

    public string? Description { get; set; }

    public int Stock { get; set; }

    public int ReservedStock { get; set; }

    public long UsableStock { get; set; }

    public long UsableAvailableStock { get; set; }

    public long ReservationShortage { get; set; }

    public bool HasStockMismatch { get; set; }

    public int ExpiringSoonBatchCount { get; set; }

    public int ExpiredBatchCount { get; set; }

    public int UnverifiedBatchCount { get; set; }

    public List<PharmacistInventoryBatchDto> Batches
    { get; set; } = [];
}

public sealed class PharmacistInventoryBatchDto
{
    public int Id { get; set; }

    public string? BatchNumber { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    public int Stock { get; set; }

    public string ExpiryStatus { get; set; } = "";

    public bool IsUsable { get; set; }
}