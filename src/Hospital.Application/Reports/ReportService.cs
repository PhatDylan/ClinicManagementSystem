using Hospital.Application.Common;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Domain.Reports;

namespace Hospital.Application.Reports;

public sealed class ReportService(IReportRepository repo)
    : IReportService
{
    // =====================================================
    // CONSTANTS
    // =====================================================

    private const int ExpiryWarningDays = 30;

    private const string Valid = "Valid";

    private const string ExpiringSoon = "ExpiringSoon";

    private const string Expired = "Expired";

    private const string Unverified = "Unverified";

    // =====================================================
    // VIETNAM TIME ZONE
    // =====================================================

    private static readonly TimeZoneInfo VietnamTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById(
            "Asia/Ho_Chi_Minh");

    private static DateOnly LocalDate(DateTime utc)
    {
        var utcValue = DateTime.SpecifyKind(
            utc,
            DateTimeKind.Utc);

        var local = TimeZoneInfo.ConvertTimeFromUtc(
            utcValue,
            VietnamTimeZone);

        return DateOnly.FromDateTime(local);
    }

    private static DateOnly Today =>
        LocalDate(DateTime.UtcNow);

    // =====================================================
    // RESOLVE DATE RANGE
    // =====================================================

    private static (
        DateOnly From,
        DateOnly To,
        DateTime StartUtc,
        DateTime EndUtc
    )? ResolveRange(
        DateOnly? from,
        DateOnly? to)
    {
        var today = Today;

        var end = to ?? today;

        // Kiểm tra trước khi AddDays để tránh tràn ngày.

        if (end == DateOnly.MaxValue ||

            (!from.HasValue &&
             end.DayNumber < 6))
        {
            return null;
        }

        // Mặc định lấy 7 ngày gần nhất.

        var start = from ?? end.AddDays(-6);

        if (start > end ||

            start == DateOnly.MinValue ||

            end.DayNumber - start.DayNumber > 365)
        {
            return null;
        }

        // Lấy từ đầu ngày bắt đầu
        // đến đầu ngày tiếp theo của ngày kết thúc.

        var localStart = start.ToDateTime(
            TimeOnly.MinValue);

        var localEndExclusive = end

            .AddDays(1)

            .ToDateTime(TimeOnly.MinValue);

        var startUtc = TimeZoneInfo.ConvertTimeToUtc(
            localStart,
            VietnamTimeZone);

        var endUtc = TimeZoneInfo.ConvertTimeToUtc(
            localEndExclusive,
            VietnamTimeZone);

        return (
            start,
            end,
            startUtc,
            endUtc
        );
    }

    // =====================================================
    // DATE RANGE
    // =====================================================

    private static List<DateOnly> DateRange(
        DateOnly from,
        DateOnly to)
    {
        var dates = new List<DateOnly>();

        for (var date = from;
             date <= to;
             date = date.AddDays(1))
        {
            dates.Add(date);
        }

        return dates;
    }

    // =====================================================
    // BUILD APPOINTMENT REPORT
    // =====================================================

    private static AppointmentReportDto BuildAppointments(
        List<AppointmentActivityRow> rows,
        DateOnly from,
        DateOnly to)
    {
        var total = rows.Count;

        var completed = rows.Count(a =>
            a.Status == AppointmentStatus.Completed);

        var grouped = rows

            .GroupBy(a =>
                LocalDate(a.AppointmentDate))

            .ToDictionary(
                g => g.Key,
                g => g.Count());

        return new AppointmentReportDto
        {
            TotalAppointments = total,

            Booked = rows.Count(a =>
                a.Status == AppointmentStatus.Booked),

            Waiting = rows.Count(a =>
                a.Status == AppointmentStatus.Waiting),

            InProgress = rows.Count(a =>
                a.Status == AppointmentStatus.InProgress),

            Completed = completed,

            Cancelled = rows.Count(a =>
                a.Status == AppointmentStatus.Cancelled),

            Missed = rows.Count(a =>
                a.Status == AppointmentStatus.Missed),

            // ==================== FOLLOW-UP ====================

            FollowUpCount = rows.Count(a =>
                a.IsFollowUp),

            PendingFollowUpCount = rows.Count(a =>
                a.IsFollowUp &&
                a.Status == AppointmentStatus.PendingFollowUp),

            // ==================== COMPLETION RATE ====================

            CompletionRate = total == 0

                ? 0m

                : Math.Round(
                    completed * 100m / total,
                    2),

            // ==================== DAILY APPOINTMENTS ====================

            DailyAppointments = DateRange(from, to)

                .Select(date => new DailyCountDto
                {
                    Date = date,

                    Count =
                        grouped.GetValueOrDefault(date)
                })

                .ToList()
        };
    }

    // =====================================================
    // BUILD DOCTOR ACTIVITIES
    // =====================================================

    private static List<DoctorActivityDto>
        BuildDoctorActivities(
            List<AppointmentActivityRow> appointments,
            List<DoctorActivityRow> doctors)
    {
        // Không tính lịch tái khám chưa xác nhận
        // vào số lịch chính thức của bác sĩ.

        var grouped = appointments

            .Where(a =>
                a.Status !=
                    AppointmentStatus.PendingFollowUp)

            .GroupBy(a => a.DoctorId)

            .ToDictionary(
                g => g.Key,
                g => g.ToList());

        var result = new List<DoctorActivityDto>();

        foreach (var doctor in doctors)
        {
            var rows = grouped.GetValueOrDefault(
                doctor.DoctorId) ?? [];

            // Giữ số liệu lịch sử của bác sĩ
            // đã ngừng hoạt động.

            if (!doctor.IsActive &&
                rows.Count == 0)
            {
                continue;
            }

            var total = rows.Count;

            var booked = rows.Count(a =>
                a.Status == AppointmentStatus.Booked);

            var waiting = rows.Count(a =>
                a.Status == AppointmentStatus.Waiting);

            var inProgress = rows.Count(a =>
                a.Status == AppointmentStatus.InProgress);

            var completed = rows.Count(a =>
                a.Status == AppointmentStatus.Completed);

            var cancelled = rows.Count(a =>
                a.Status == AppointmentStatus.Cancelled);

            var missed = rows.Count(a =>
                a.Status == AppointmentStatus.Missed);

            var followUps = rows.Count(a =>
                a.IsFollowUp);

            // Không tính lịch hủy vào mẫu số.
            // Lịch tái khám chưa xác nhận
            // đã được loại ở trên.

            var eligible = total - cancelled;

            result.Add(new DoctorActivityDto
            {
                DoctorId = doctor.DoctorId,

                DoctorName = doctor.DoctorName,

                Specialty = doctor.Specialty,

                IsActive = doctor.IsActive,

                TotalAppointments = total,

                Booked = booked,

                Waiting = waiting,

                InProgress = inProgress,

                Completed = completed,

                Cancelled = cancelled,

                Missed = missed,

                FollowUpCount = followUps,

                EligibleAppointments = eligible,

                CompletionRate = eligible == 0

                    ? null

                    : Math.Round(
                        completed * 100m / eligible,
                        2)
            });
        }

        return result

            .OrderByDescending(x =>
                x.Completed)

            .ThenByDescending(x =>
                x.TotalAppointments)

            .ThenBy(x =>
                x.DoctorName)

            .ToList();
    }

    // =====================================================
    // BUILD REVENUE REPORT
    // =====================================================

    private static RevenueReportDto BuildRevenue(
        List<InvoiceReportRow> invoices,
        List<PaymentReportRow> payments,
        DateOnly from,
        DateOnly to)
    {
        var grouped = payments

            .GroupBy(p =>
                LocalDate(p.PaidAt))

            .ToDictionary(
                g => g.Key,
                g => g.Sum(p => p.Amount));

        return new RevenueReportDto
        {
            // Tổng số hóa đơn hợp lệ trong kỳ.

            InvoiceCount =
                invoices.Count,

            // Tổng giá trị hóa đơn được lập.

            TotalBilled =
                invoices.Sum(i =>
                    i.TotalAmount),

            // Tổng tiền thực tế đã thu.

            TotalCollected =
                payments.Sum(p =>
                    p.Amount),

            // Tổng tiền mặt đã thu.

            CashCollected = payments

                .Where(p =>
                    p.Method == PaymentMethod.Cash)

                .Sum(p =>
                    p.Amount),

            // Công nợ của các hóa đơn được lập trong kỳ.

            OutstandingAmount = invoices.Sum(i =>

                Math.Max(
                    0m,
                    i.TotalAmount - i.PaidAmount)),

            // ==================== DAILY REVENUE ====================

            DailyCollected = DateRange(from, to)

                .Select(date => new DailyRevenueDto
                {
                    Date = date,

                    Amount =
                        grouped.GetValueOrDefault(date)
                })

                .ToList()
        };
    }

    // =====================================================
    // MEDICATION EXPIRY STATUS
    // =====================================================

    private static string GetExpiryStatus(
        MedicationBatchReportRow batch,
        DateOnly today)
    {
        // Thiếu mã lô hoặc hạn sử dụng:
        // chưa xác minh.

        if (string.IsNullOrWhiteSpace(
                batch.BatchNumber) ||

            !batch.ExpiryDate.HasValue)
        {
            return Unverified;
        }

        var expiryDate = batch.ExpiryDate.Value;

        // Hạn sử dụng trước ngày hiện tại.

        if (expiryDate < today)
        {
            return Expired;
        }

        // Sắp hết hạn trong 30 ngày.

        if (expiryDate <=
            today.AddDays(ExpiryWarningDays))
        {
            return ExpiringSoon;
        }

        return Valid;
    }

    // =====================================================
    // BUILD SINGLE MEDICATION STOCK
    // =====================================================

    private static MedicationStockDto BuildMedicationStock(
        MedicationStockRow medication,
        DateOnly today)
    {
        // =====================================================
        // CHECK TOTAL STOCK
        // =====================================================

        var totalBatchStock =
            medication.Batches.Sum(
                b => (long)b.Stock);

        var hasStockMismatch =

            medication.Stock < 0 ||

            medication.ReservedStock < 0 ||

            medication.ReservedStock >
                medication.Stock ||

            medication.Batches.Any(b =>
                b.Stock < 0) ||

            totalBatchStock != medication.Stock;

        // =====================================================
        // ACTIVE STOCK BATCHES
        // =====================================================

        // Chỉ thống kê hạn sử dụng của lô còn tồn.
        // Lô đã xuất hết không tạo cảnh báo hạn sử dụng.

        var batches = medication.Batches

            .Where(b => b.Stock > 0)

            .Select(b => new
            {
                Batch = b,

                Status = GetExpiryStatus(
                    b,
                    today)
            })

            .ToList();

        // =====================================================
        // VALID MEDICATION STOCK
        // =====================================================

        var usableBatches = batches

            .Where(b =>

                b.Status == Valid ||

                b.Status == ExpiringSoon)

            .ToList();

        var usableStock = usableBatches.Sum(
            b => (long)b.Batch.Stock);

        // Tồn còn hạn sau khi trừ giữ chỗ.

        var usableAvailableStock = hasStockMismatch

            ? 0L

            : Math.Max(
                0L,
                usableStock -
                medication.ReservedStock);

        // =====================================================
        // RESERVATION SHORTAGE
        // =====================================================

        var reservationShortage = Math.Max(

            0L,

            medication.ReservedStock -
            usableStock);

        // =====================================================
        // EXPIRING SOON
        // =====================================================

        var expiringSoonBatches = batches

            .Where(b =>
                b.Status == ExpiringSoon)

            .ToList();

        // =====================================================
        // EXPIRED
        // =====================================================

        var expiredBatches = batches

            .Where(b =>
                b.Status == Expired)

            .ToList();

        // =====================================================
        // UNVERIFIED
        // =====================================================

        var unverifiedBatches = batches

            .Where(b =>
                b.Status == Unverified)

            .ToList();

        // =====================================================
        // NEAREST VALID EXPIRY
        // =====================================================

        var nearestExpiryDate = usableBatches

            .Select(b =>
                b.Batch.ExpiryDate)

            .Min();

        // =====================================================
        // RETURN MEDICATION STOCK
        // =====================================================

        return new MedicationStockDto
        {
            Id = medication.Id,

            Name = medication.Name,

            Unit = medication.Unit,

            Stock = medication.Stock,

            Price = medication.Price,

            ReservedStock =
                medication.ReservedStock,

            // ==================== USABLE STOCK ====================

            UsableStock =
                usableStock,

            UsableAvailableStock =
                usableAvailableStock,

            ReservationShortage =
                reservationShortage,

            // ==================== BATCH COUNTS ====================

            ExpiringSoonBatchCount =
                expiringSoonBatches.Count,

            ExpiredBatchCount =
                expiredBatches.Count,

            UnverifiedBatchCount =
                unverifiedBatches.Count,

            // ==================== STOCK QUANTITIES ====================

            ExpiringSoonStock =
                expiringSoonBatches.Sum(
                    b => (long)b.Batch.Stock),

            ExpiredStock =
                expiredBatches.Sum(
                    b => (long)b.Batch.Stock),

            UnverifiedStock =
                unverifiedBatches.Sum(
                    b => (long)b.Batch.Stock),

            // ==================== EXPIRY ====================

            NearestExpiryDate =
                nearestExpiryDate,

            // ==================== CONSISTENCY ====================

            HasStockMismatch =
                hasStockMismatch
        };
    }

    // =====================================================
    // BUILD MEDICATION REPORT
    // =====================================================

    private static MedicationReportDto BuildMedications(
        List<MedicationStockRow> medications,
        int lowStockThreshold)
    {
        var today = Today;

        // ==================== BUILD EACH MEDICATION ====================

        var items = medications

            .Select(m =>
                BuildMedicationStock(
                    m,
                    today))

            .ToList();

        // Chỉ dùng tồn hợp lệ để thống kê thiếu hàng.
        // Thuốc có tồn kho bị lệch được báo riêng.

        var consistentItems = items

            .Where(m =>
                !m.HasStockMismatch)

            .ToList();

        // =====================================================
        // LOW STOCK
        // =====================================================

        var lowStockItems = consistentItems

            .Where(m =>
                m.UsableAvailableStock <=
                    lowStockThreshold)

            .OrderBy(m =>
                m.UsableAvailableStock)

            .ThenBy(m =>
                m.Name)

            .ToList();

        // =====================================================
        // EXPIRING SOON ITEMS
        // =====================================================

        var expiringSoonItems = items

            .Where(m =>
                m.ExpiringSoonBatchCount > 0)

            .OrderBy(m =>
                m.NearestExpiryDate)

            .ThenBy(m =>
                m.Name)

            .ToList();

        // =====================================================
        // EXPIRED ITEMS
        // =====================================================

        var expiredItems = items

            .Where(m =>
                m.ExpiredBatchCount > 0)

            .OrderByDescending(m =>
                m.ExpiredStock)

            .ThenBy(m =>
                m.Name)

            .ToList();

        // =====================================================
        // UNVERIFIED ITEMS
        // =====================================================

        var unverifiedItems = items

            .Where(m =>
                m.UnverifiedBatchCount > 0)

            .OrderByDescending(m =>
                m.UnverifiedStock)

            .ThenBy(m =>
                m.Name)

            .ToList();

        // =====================================================
        // STOCK MISMATCH
        // =====================================================

        var stockMismatchItems = items

            .Where(m =>
                m.HasStockMismatch)

            .OrderBy(m =>
                m.Name)

            .ToList();

        // =====================================================
        // RESERVATION SHORTAGE
        // =====================================================

        var reservationShortageItems = consistentItems

            .Where(m =>
                m.ReservationShortage > 0)

            .OrderByDescending(m =>
                m.ReservationShortage)

            .ThenBy(m =>
                m.Name)

            .ToList();

        // =====================================================
        // RETURN MEDICATION REPORT
        // =====================================================

        return new MedicationReportDto
        {
            // ==================== GENERAL ====================

            TotalMedications =
                medications.Count,

            LowStockThreshold =
                lowStockThreshold,

            // Còn tồn hợp lệ nhưng dưới ngưỡng
            // hoặc bằng ngưỡng cảnh báo.

            LowStockCount =
                consistentItems.Count(m =>

                    m.UsableAvailableStock > 0 &&

                    m.UsableAvailableStock <=
                        lowStockThreshold),

            // Không còn tồn khả dụng hợp lệ.

            OutOfStockCount =
                consistentItems.Count(m =>
                    m.UsableAvailableStock <= 0),

            // Tồn vật lý bằng 0.

            PhysicalOutOfStockCount =
                items.Count(m =>
                    m.Stock == 0),

            // ==================== EXPIRY WARNING ====================

            ExpiryWarningDays =
                ExpiryWarningDays,

            // Đếm số loại thuốc có cảnh báo.

            ExpiringSoonCount =
                expiringSoonItems.Count,

            ExpiredCount =
                expiredItems.Count,

            UnverifiedCount =
                unverifiedItems.Count,

            // ==================== BATCH STATISTICS ====================

            // Tổng số lô đang còn tồn kho.

            TotalBatchCount =
                medications.Sum(m =>
                    m.Batches.Count(b =>
                        b.Stock > 0)),

            ExpiringSoonBatchCount =
                items.Sum(m =>
                    m.ExpiringSoonBatchCount),

            ExpiredBatchCount =
                items.Sum(m =>
                    m.ExpiredBatchCount),

            UnverifiedBatchCount =
                items.Sum(m =>
                    m.UnverifiedBatchCount),

            // ==================== STOCK CONSISTENCY ====================

            StockMismatchCount =
                stockMismatchItems.Count,

            ReservationShortageCount =
                reservationShortageItems.Count,

            // ==================== RETAIL VALUE ====================

            EstimatedRetailValue =
                medications.Sum(m =>
                    m.Stock * m.Price),

            // ==================== DETAILS ====================

            LowStockItems =
                lowStockItems,

            ExpiringSoonItems =
                expiringSoonItems,

            ExpiredItems =
                expiredItems,

            UnverifiedItems =
                unverifiedItems,

            StockMismatchItems =
                stockMismatchItems,

            ReservationShortageItems =
                reservationShortageItems
        };
    }

    // =====================================================
    // VALIDATE LOW STOCK THRESHOLD
    // =====================================================

    private static bool IsValidStockThreshold(
        int lowStockThreshold)
    {
        return lowStockThreshold >= 0 &&
               lowStockThreshold <= 100000;
    }

    // =====================================================
    // GET APPOINTMENT REPORT
    // =====================================================

    public async Task<ApiResponse<AppointmentReportDto>>
        GetAppointmentReportAsync(
            DateOnly? from,
            DateOnly? to,
            CancellationToken ct = default)
    {
        var range = ResolveRange(from, to);

        if (range is null)
        {
            return ApiResponse<AppointmentReportDto>.Fail(

                "Khoảng ngày không hợp lệ. Tối đa 366 ngày.",

                400);
        }

        var r = range.Value;

        var appointments =
            await repo.GetAppointmentActivityAsync(
                r.StartUtc,
                r.EndUtc,
                ct);

        var result = BuildAppointments(
            appointments,
            r.From,
            r.To);

        return ApiResponse<AppointmentReportDto>.Ok(

            result,

            "Thống kê lượt khám thành công.");
    }

    // =====================================================
    // GET REVENUE REPORT
    // =====================================================

    public async Task<ApiResponse<RevenueReportDto>>
        GetRevenueReportAsync(
            DateOnly? from,
            DateOnly? to,
            CancellationToken ct = default)
    {
        var range = ResolveRange(from, to);

        if (range is null)
        {
            return ApiResponse<RevenueReportDto>.Fail(

                "Khoảng ngày không hợp lệ. Tối đa 366 ngày.",

                400);
        }

        var r = range.Value;

        // Không chạy song song query trên
        // cùng một HospitalDbContext.

        var invoices =
            await repo.GetInvoicesAsync(
                r.StartUtc,
                r.EndUtc,
                ct);

        var payments =
            await repo.GetPaymentsAsync(
                r.StartUtc,
                r.EndUtc,
                ct);

        var result = BuildRevenue(
            invoices,
            payments,
            r.From,
            r.To);

        return ApiResponse<RevenueReportDto>.Ok(

            result,

            "Thống kê tài chính thành công.");
    }

    // =====================================================
    // GET MEDICATION REPORT
    // =====================================================

    public async Task<ApiResponse<MedicationReportDto>>
        GetMedicationReportAsync(
            int lowStockThreshold,
            CancellationToken ct = default)
    {
        if (!IsValidStockThreshold(
            lowStockThreshold))
        {
            return ApiResponse<MedicationReportDto>.Fail(

                "Ngưỡng tồn kho phải từ 0 đến 100000.",

                400);
        }

        var medications =
            await repo.GetMedicationStocksAsync(ct);

        var result = BuildMedications(
            medications,
            lowStockThreshold);

        return ApiResponse<MedicationReportDto>.Ok(

            result,

            "Thống kê tồn kho và hạn sử dụng thành công.");
    }

    // =====================================================
    // GET DASHBOARD
    // =====================================================

    public async Task<ApiResponse<DashboardDto>>
        GetDashboardAsync(
            DateOnly? from,
            DateOnly? to,
            int lowStockThreshold,
            CancellationToken ct = default)
    {
        // ==================== VALIDATE DATE ====================

        var range = ResolveRange(from, to);

        if (range is null)
        {
            return ApiResponse<DashboardDto>.Fail(

                "Khoảng ngày không hợp lệ. Tối đa 366 ngày.",

                400);
        }

        // ==================== VALIDATE STOCK ====================

        if (!IsValidStockThreshold(
            lowStockThreshold))
        {
            return ApiResponse<DashboardDto>.Fail(

                "Ngưỡng tồn kho không hợp lệ.",

                400);
        }

        var r = range.Value;

        // =====================================================
        // GET DATABASE DATA
        // =====================================================

        // ==================== APPOINTMENTS ====================

        var appointments =
            await repo.GetAppointmentActivityAsync(
                r.StartUtc,
                r.EndUtc,
                ct);

        // ==================== INVOICES ====================

        var invoices =
            await repo.GetInvoicesAsync(
                r.StartUtc,
                r.EndUtc,
                ct);

        // ==================== PAYMENTS ====================

        var payments =
            await repo.GetPaymentsAsync(
                r.StartUtc,
                r.EndUtc,
                ct);

        // ==================== MEDICATIONS ====================

        // Lấy tồn kho và hạn sử dụng hiện tại.
        // Không phụ thuộc khoảng ngày thống kê.

        var medications =
            await repo.GetMedicationStocksAsync(ct);

        // ==================== SERVICES ====================

        var services =
            await repo.GetServiceUsageAsync(
                r.StartUtc,
                r.EndUtc,
                ct);

        // ==================== DOCTORS ====================

        var doctors =
            await repo.GetDoctorsForReportAsync(ct);

        // =====================================================
        // BUILD DASHBOARD
        // =====================================================

        var dashboard = new DashboardDto
        {
            // ==================== APPOINTMENTS ====================

            Appointments = BuildAppointments(

                appointments,

                r.From,

                r.To),

            // ==================== REVENUE ====================

            Revenue = BuildRevenue(

                invoices,

                payments,

                r.From,

                r.To),

            // ==================== MEDICATIONS ====================

            Medications = BuildMedications(

                medications,

                lowStockThreshold),

            // ==================== TOP SERVICES ====================

            TopServices = services

                .Select(s => new ServiceUsageDto
                {
                    ServiceId =
                        s.ServiceId,

                    ServiceName =
                        s.ServiceName,

                    OrderCount =
                        s.OrderCount
                })

                .OrderByDescending(s =>
                    s.OrderCount)

                .ThenBy(s =>
                    s.ServiceName)

                .ToList(),

            // ==================== DOCTOR ACTIVITIES ====================

            DoctorActivities = BuildDoctorActivities(

                appointments,

                doctors)
        };

        return ApiResponse<DashboardDto>.Ok(

            dashboard,

            "Lấy Dashboard thành công.");
    }
}