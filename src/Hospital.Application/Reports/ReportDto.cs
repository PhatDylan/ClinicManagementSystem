namespace Hospital.Application.Reports;

// =====================================================
// DAILY COUNT
// =====================================================

public sealed class DailyCountDto
{
    public DateOnly Date { get; set; }

    public int Count { get; set; }
}

// =====================================================
// DAILY REVENUE
// =====================================================

public sealed class DailyRevenueDto
{
    public DateOnly Date { get; set; }

    public decimal Amount { get; set; }
}

// =====================================================
// APPOINTMENT REPORT
// =====================================================

public sealed class AppointmentReportDto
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

    public decimal CompletionRate { get; set; }

    public List<DailyCountDto> DailyAppointments
    { get; set; } = [];
}

// =====================================================
// REVENUE REPORT
// =====================================================

public sealed class RevenueReportDto
{
    public decimal TotalBilled { get; set; }

    public decimal TotalCollected { get; set; }

    public decimal CashCollected { get; set; }

    public decimal OutstandingAmount { get; set; }

    public int InvoiceCount { get; set; }

    public List<DailyRevenueDto> DailyCollected
    { get; set; } = [];
}

// =====================================================
// SERVICE USAGE
// =====================================================

public sealed class ServiceUsageDto
{
    public int ServiceId { get; set; }

    public string ServiceName { get; set; } = "";

    public int OrderCount { get; set; }
}

// =====================================================
// MEDICATION STOCK DETAIL
// =====================================================

public sealed class MedicationStockDto
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string Unit { get; set; } = "";

    // Tổng tồn vật lý.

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

    // ==================== EXPIRY QUANTITIES ====================

    public long ExpiringSoonStock { get; set; }

    public long ExpiredStock { get; set; }

    public long UnverifiedStock { get; set; }

    // Hạn gần nhất trong các lô còn hạn,
    // đã xác minh và còn tồn kho.

    public DateOnly? NearestExpiryDate { get; set; }

    // ==================== CONSISTENCY ====================

    public bool HasStockMismatch { get; set; }
}

// =====================================================
// MEDICATION REPORT
// =====================================================

public sealed class MedicationReportDto
{
    // ==================== GENERAL ====================

    public int TotalMedications { get; set; }

    public int LowStockThreshold { get; set; } = 10;

    public int LowStockCount { get; set; }

    // Không còn tồn đủ điều kiện giữ chỗ.

    public int OutOfStockCount { get; set; }

    // Tồn vật lý bằng 0.

    public int PhysicalOutOfStockCount { get; set; }

    // ==================== EXPIRY - MEDICATION COUNTS ====================

    // Số loại thuốc có ít nhất một lô sắp hết hạn.

    public int? ExpiringSoonCount { get; set; }

    // Số loại thuốc có ít nhất một lô hết hạn.

    public int? ExpiredCount { get; set; }

    // Số loại thuốc có lô chưa xác minh.

    public int? UnverifiedCount { get; set; }

    public int ExpiryWarningDays { get; set; } = 30;

    // ==================== EXPIRY - BATCH COUNTS ====================

    public int TotalBatchCount { get; set; }

    public int ExpiringSoonBatchCount { get; set; }

    public int ExpiredBatchCount { get; set; }

    public int UnverifiedBatchCount { get; set; }

    // ==================== STOCK CONSISTENCY ====================

    public int StockMismatchCount { get; set; }

    // Số loại thuốc không còn đủ tồn còn hạn
    // để đáp ứng các đơn đã giữ chỗ.

    public int ReservationShortageCount { get; set; }

    // ==================== RETAIL VALUE ====================

    // Giá trị bán lẻ ước tính của toàn bộ tồn vật lý.
    // Bao gồm thuốc hết hạn và chưa xác minh.
    // Không phải giá vốn hoặc giá trị có thể thu hồi.

    public decimal EstimatedRetailValue { get; set; }

    // ==================== DETAILS ====================

    public List<MedicationStockDto> LowStockItems
    { get; set; } = [];

    public List<MedicationStockDto> ExpiringSoonItems
    { get; set; } = [];

    public List<MedicationStockDto> ExpiredItems
    { get; set; } = [];

    public List<MedicationStockDto> UnverifiedItems
    { get; set; } = [];

    public List<MedicationStockDto> StockMismatchItems
    { get; set; } = [];

    public List<MedicationStockDto> ReservationShortageItems
    { get; set; } = [];
}

// =====================================================
// DOCTOR ACTIVITY
// =====================================================

public sealed class DoctorActivityDto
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

    // Không bao gồm lịch hủy và tái khám chưa xác nhận.

    public int EligibleAppointments { get; set; }

    public decimal? CompletionRate { get; set; }
}

// =====================================================
// DASHBOARD
// =====================================================

public sealed class DashboardDto
{
    public AppointmentReportDto Appointments
    { get; set; } = new();

    public RevenueReportDto Revenue
    { get; set; } = new();

    public MedicationReportDto Medications
    { get; set; } = new();

    public List<ServiceUsageDto> TopServices
    { get; set; } = [];

    public List<DoctorActivityDto> DoctorActivities
    { get; set; } = [];
}