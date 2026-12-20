namespace Hospital.BlazorServer.Models;

// =====================================================
// API ENVELOPE
// =====================================================

public sealed class ApiEnvelope<T>
{
    public bool Success { get; set; }

    public int StatusCode { get; set; }

    public int Code { get; set; }

    public string? Message { get; set; }

    public T? Data { get; set; }
}

public sealed class ApiException(
    string message,
    int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

// =====================================================
// AUTH SESSION
// =====================================================

public sealed class AuthSession
{
    public string Token { get; set; } = "";

    public int UserId { get; set; }

    public string UserName { get; set; } = "";

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public List<string> Roles { get; set; } = [];

    public List<string> Permissions { get; set; } = [];
}

// =====================================================
// DAILY COUNT
// =====================================================

public sealed class DailyCountModel
{
    public DateOnly Date { get; set; }

    public int Count { get; set; }
}

// =====================================================
// DAILY AMOUNT
// =====================================================

public sealed class DailyAmountModel
{
    public DateOnly Date { get; set; }

    public decimal Amount { get; set; }
}

// =====================================================
// APPOINTMENT KPIS
// =====================================================

public sealed class AppointmentKpis
{
    public int TotalAppointments { get; set; }

    public int Booked { get; set; }

    public int Waiting { get; set; }

    public int InProgress { get; set; }

    public int Completed { get; set; }

    public int Cancelled { get; set; }

    public int Missed { get; set; }

    // ==================== FOLLOW-UP ====================

    public int FollowUpCount { get; set; }

    public int PendingFollowUpCount { get; set; }

    // ==================== PERFORMANCE ====================

    public decimal CompletionRate { get; set; }

    public List<DailyCountModel> DailyAppointments
    { get; set; } = [];
}

// =====================================================
// REVENUE KPIS
// =====================================================

public sealed class RevenueKpis
{
    public decimal TotalBilled { get; set; }

    public decimal TotalCollected { get; set; }

    public decimal CashCollected { get; set; }

    public decimal OutstandingAmount { get; set; }

    public int InvoiceCount { get; set; }

    public List<DailyAmountModel> DailyCollected
    { get; set; } = [];
}

// =====================================================
// MEDICATION SUMMARY
// =====================================================

public sealed class MedicationSummary
{
    // ==================== GENERAL ====================

    public int TotalMedications { get; set; }

    public int LowStockThreshold { get; set; } = 10;

    public int LowStockCount { get; set; }

    // Không còn tồn khả dụng hợp lệ.

    public int OutOfStockCount { get; set; }

    // Tồn vật lý bằng 0.

    public int PhysicalOutOfStockCount { get; set; }

    // ==================== EXPIRY MEDICATION COUNTS ====================

    public int? ExpiringSoonCount { get; set; }

    public int? ExpiredCount { get; set; }

    public int? UnverifiedCount { get; set; }

    public int ExpiryWarningDays { get; set; } = 30;

    // ==================== EXPIRY BATCH COUNTS ====================

    public int TotalBatchCount { get; set; }

    public int ExpiringSoonBatchCount { get; set; }

    public int ExpiredBatchCount { get; set; }

    public int UnverifiedBatchCount { get; set; }

    // ==================== STOCK CONSISTENCY ====================

    public int StockMismatchCount { get; set; }

    public int ReservationShortageCount { get; set; }

    // ==================== EXPIRY TRACKING ====================

    // Backend đã cung cấp dữ liệu thống kê.

    public bool HasExpiryTracking =>

        ExpiringSoonCount.HasValue &&

        ExpiredCount.HasValue;

    // ==================== WARNING HELPERS ====================

    public bool HasExpiringSoon =>
        ExpiringSoonCount.GetValueOrDefault() > 0;

    public bool HasExpired =>
        ExpiredCount.GetValueOrDefault() > 0;

    public bool HasUnverified =>
        UnverifiedCount.GetValueOrDefault() > 0;

    public bool HasStockMismatch =>
        StockMismatchCount > 0;

    public bool HasReservationShortage =>
        ReservationShortageCount > 0;

    public bool HasWarnings =>

        LowStockCount > 0 ||

        OutOfStockCount > 0 ||

        HasExpiringSoon ||

        HasExpired ||

        HasUnverified ||

        HasStockMismatch ||

        HasReservationShortage;

    // ==================== RETAIL VALUE ====================

    public decimal EstimatedRetailValue { get; set; }

    // ==================== STOCK ITEMS ====================

    public List<MedicationItem> LowStockItems
    { get; set; } = [];

    public List<MedicationItem> ExpiringSoonItems
    { get; set; } = [];

    public List<MedicationItem> ExpiredItems
    { get; set; } = [];

    public List<MedicationItem> UnverifiedItems
    { get; set; } = [];

    public List<MedicationItem> StockMismatchItems
    { get; set; } = [];

    public List<MedicationItem> ReservationShortageItems
    { get; set; } = [];
}

// =====================================================
// MEDICATION ITEM
// =====================================================

public sealed class MedicationItem
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string Unit { get; set; } = "";

    public int Stock { get; set; }

    public decimal Price { get; set; }

    // ==================== RESERVED STOCK ====================

    public int ReservedStock { get; set; }

    // ==================== USABLE STOCK ====================

    public long UsableStock { get; set; }

    public long UsableAvailableStock { get; set; }

    public long ReservationShortage { get; set; }

    // ==================== EXPIRY BATCH COUNTS ====================

    public int ExpiringSoonBatchCount { get; set; }

    public int ExpiredBatchCount { get; set; }

    public int UnverifiedBatchCount { get; set; }

    // ==================== EXPIRY STOCK QUANTITIES ====================

    public long ExpiringSoonStock { get; set; }

    public long ExpiredStock { get; set; }

    public long UnverifiedStock { get; set; }

    // ==================== EXPIRY ====================

    public DateOnly? NearestExpiryDate { get; set; }

    // ==================== CONSISTENCY ====================

    public bool HasStockMismatch { get; set; }

    // ==================== WARNING HELPERS ====================

    public bool HasExpiringSoon =>
        ExpiringSoonBatchCount > 0;

    public bool HasExpired =>
        ExpiredBatchCount > 0;

    public bool HasUnverified =>
        UnverifiedBatchCount > 0;
}

// =====================================================
// SERVICE USAGE
// =====================================================

public sealed class ServiceUsageItem
{
    public int ServiceId { get; set; }

    public string ServiceName { get; set; } = "";

    public int OrderCount { get; set; }
}

// =====================================================
// DOCTOR ACTIVITY
// =====================================================

public sealed class DoctorActivityModel
{
    public int DoctorId { get; set; }

    public string DoctorName { get; set; } = "";

    public string Specialty { get; set; } = "";

    public bool IsActive { get; set; }

    public int TotalAppointments { get; set; }

    public int Booked { get; set; }

    public int Waiting { get; set; }

    public int InProgress { get; set; }

    public int Completed { get; set; }

    public int Cancelled { get; set; }

    public int Missed { get; set; }

    public int FollowUpCount { get; set; }

    public int EligibleAppointments { get; set; }

    public decimal? CompletionRate { get; set; }
}

// =====================================================
// DASHBOARD MODEL
// =====================================================

public sealed class DashboardModel
{
    public AppointmentKpis Appointments
    { get; set; } = new();

    public RevenueKpis Revenue
    { get; set; } = new();

    public MedicationSummary Medications
    { get; set; } = new();

    public List<ServiceUsageItem> TopServices
    { get; set; } = [];

    public List<DoctorActivityModel> DoctorActivities
    { get; set; } = [];
}