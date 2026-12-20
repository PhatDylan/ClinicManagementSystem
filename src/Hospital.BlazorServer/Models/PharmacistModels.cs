namespace Hospital.BlazorServer.Models;

// =====================================================
// INVENTORY
// =====================================================

public sealed class PharmacistInventoryModel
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

    public List<PharmacistBatchModel> Batches
    { get; set; } = [];
}

public sealed class PharmacistBatchModel
{
    public int Id { get; set; }
    public string? BatchNumber { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public int Stock { get; set; }
    public string ExpiryStatus { get; set; } = "";
    public bool IsUsable { get; set; }
}

// =====================================================
// PRESCRIPTION
// =====================================================

public sealed class PharmacistPrescriptionModel
{
    public int Id { get; set; }
    public int MedicalRecordId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? Notes { get; set; }

    public List<PharmacistPrescriptionDetailModel> Details
    { get; set; } = [];

    public decimal TotalAmount =>
        Details.Sum(d => d.Quantity * d.UnitPrice);
}

public sealed class PharmacistPrescriptionDetailModel
{
    public int Id { get; set; }
    public int MedicationId { get; set; }

    public string MedicationName { get; set; } = "";
    public string Unit { get; set; } = "";

    public int Quantity { get; set; }
    public string Dosage { get; set; } = "";
    public decimal UnitPrice { get; set; }
}

// =====================================================
// PREPARATION
// =====================================================

public sealed class PharmacistPreparationModel
{
    public int PrescriptionId { get; set; }

    public bool IsReady { get; set; }

    public Guid? PreparationVersion { get; set; }

    public List<PharmacistPreparationLineModel> Lines
    { get; set; } = [];
}

public sealed class PharmacistPreparationLineModel
{
    public int PrescriptionDetailId { get; set; }

    public int MedicationId { get; set; }

    public int RequiredQuantity { get; set; }

    public int PickedQuantity { get; set; }

    public bool IsVerified { get; set; }

    public int? PharmacistUserId { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateOnly? UsableThrough { get; set; }

    public List<PharmacistSelectedBatchModel> Batches
    { get; set; } = [];

    public List<PharmacistBatchOptionModel> AvailableBatches
    { get; set; } = [];
}

public sealed class PharmacistSelectedBatchModel
{
    public int BatchId { get; set; }

    public string? BatchNumber { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    public int Quantity { get; set; }
}

public sealed class PharmacistBatchOptionModel
{
    public int BatchId { get; set; }

    public string? BatchNumber { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    public int Stock { get; set; }

    public DateTime ReceivedAt { get; set; }

    public int? DaysUntilExpiry { get; set; }

    public string ExpiryStatus { get; set; } = "";

    public bool IsUsable { get; set; }

    // Dữ liệu riêng của Frontend.

    public int SelectedQuantity { get; set; }
}

// =====================================================
// DISPENSATION
// =====================================================

public sealed class PharmacistDispensationModel
{
    public int Id { get; set; }

    public int PrescriptionDetailId { get; set; }

    public int MedicationId { get; set; }

    public int PharmacistUserId { get; set; }

    public int QuantityDispensed { get; set; }

    public DateTime DispensedAt { get; set; }

    public List<PharmacistSelectedBatchModel> Batches
    { get; set; } = [];
}

// =====================================================
// COMMON DISPLAY HELPERS
// =====================================================

public static class PharmacistDisplay
{
    public static DateOnly Today =>
        DateOnly.FromDateTime(
            DateTimeOffset.UtcNow
                .ToOffset(TimeSpan.FromHours(7))
                .DateTime);

    public static string ExpiryLabel(string status)
    {
        return status switch
        {
            "Valid" => "Còn hạn",
            "ExpiringSoon" => "Sắp hết hạn",
            "Expired" => "Đã hết hạn",
            "Unverified" => "Chưa xác minh",
            _ => "Chưa xác định"
        };
    }

    public static string ExpiryClass(string status)
    {
        return status switch
        {
            "Valid" => "admin-tag success",
            "ExpiringSoon" => "admin-tag warning",
            "Expired" => "admin-tag danger",
            _ => "admin-tag"
        };
    }

    public static string DateText(DateTime date)
    {
        if (date == default)
            return "—";

        var utc = date.Kind == DateTimeKind.Local

            ? date.ToUniversalTime()

            : DateTime.SpecifyKind(
                date, DateTimeKind.Utc);

        return utc.AddHours(7)
            .ToString("dd/MM/yyyy HH:mm");
    }

    public static string Money(decimal amount)
    {
        return amount.ToString(
            "N0",
            System.Globalization.CultureInfo
                .GetCultureInfo("vi-VN")) + " đ";
    }
}