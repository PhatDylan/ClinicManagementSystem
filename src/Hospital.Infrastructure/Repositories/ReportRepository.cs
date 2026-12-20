using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Domain.Reports;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class ReportRepository(HospitalDbContext db)
    : IReportRepository
{
    // =====================================================
    // APPOINTMENTS
    // =====================================================

    public Task<List<AppointmentReportRow>> GetAppointmentsAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken ct = default)
    {
        return db.Appointments

            .AsNoTracking()

            .Where(a =>
                a.AppointmentDate >= startUtc &&
                a.AppointmentDate < endUtc)

            .Select(a => new AppointmentReportRow(
                a.AppointmentDate,
                a.Status))

            .ToListAsync(ct);
    }

    // =====================================================
    // APPOINTMENT ACTIVITY
    // =====================================================

    public Task<List<AppointmentActivityRow>>
        GetAppointmentActivityAsync(
            DateTime startUtc,
            DateTime endUtc,
            CancellationToken ct = default)
    {
        return db.Appointments

            .AsNoTracking()

            .Where(a =>
                a.AppointmentDate >= startUtc &&
                a.AppointmentDate < endUtc)

            .Select(a => new AppointmentActivityRow(
                a.AppointmentDate,
                a.Status,
                a.DoctorId,
                a.PreviousMedicalRecordId.HasValue))

            .ToListAsync(ct);
    }

    // =====================================================
    // DOCTOR ACTIVITY
    // =====================================================

    public Task<List<DoctorActivityRow>>
        GetDoctorsForReportAsync(
            CancellationToken ct = default)
    {
        return db.Doctors

            .AsNoTracking()

            .Select(d => new DoctorActivityRow(
                d.Id,
                d.FullName,
                d.Specialty ?? "",
                d.IsActive))

            .ToListAsync(ct);
    }

    // =====================================================
    // INVOICES
    // =====================================================

    public Task<List<InvoiceReportRow>> GetInvoicesAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken ct = default)
    {
        return db.Invoices

            .AsNoTracking()

            .Where(i =>

                i.CreatedAt >= startUtc &&

                i.CreatedAt < endUtc &&

                i.Status != InvoiceStatus.Cancelled)

            .Select(i => new InvoiceReportRow(
                i.CreatedAt,
                i.TotalAmount,
                i.Payments.Sum(p =>
                    (decimal?)p.Amount) ?? 0m,
                i.Status))

            .ToListAsync(ct);
    }

    // =====================================================
    // PAYMENTS
    // =====================================================

    public Task<List<PaymentReportRow>> GetPaymentsAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken ct = default)
    {
        return db.Payments

            .AsNoTracking()

            .Where(p =>

                p.PaidAt >= startUtc &&

                p.PaidAt < endUtc &&

                p.Invoice.Status !=
                    InvoiceStatus.Cancelled)

            .Select(p => new PaymentReportRow(
                p.PaidAt,
                p.Amount,
                p.Method))

            .ToListAsync(ct);
    }

    // =====================================================
    // TOP SERVICES
    // =====================================================

    public async Task<List<ServiceUsageRow>>
        GetServiceUsageAsync(
            DateTime startUtc,
            DateTime endUtc,
            CancellationToken ct = default)
    {
        var data = await db.ServiceOrders

            .AsNoTracking()

            .Where(o =>

                o.OrderedAt >= startUtc &&

                o.OrderedAt < endUtc &&

                o.Status == ServiceOrderStatus.Completed)

            .GroupBy(o => new
            {
                o.ServiceId,
                o.Service.Name
            })

            .Select(g => new
            {
                ServiceId = g.Key.ServiceId,

                ServiceName = g.Key.Name,

                OrderCount = g.Count()
            })

            .OrderByDescending(x => x.OrderCount)

            .ThenBy(x => x.ServiceName)

            .Take(10)

            .ToListAsync(ct);

        return data

            .Select(x => new ServiceUsageRow(
                x.ServiceId,
                x.ServiceName,
                x.OrderCount))

            .ToList();
    }

    // =====================================================
    // MEDICATION STOCK AND EXPIRY
    // =====================================================

    public async Task<List<MedicationStockRow>>
        GetMedicationStocksAsync(
            CancellationToken ct = default)
    {
        // Chỉ lấy thuốc đang hoạt động.
        // Lấy cả các lô có tồn bằng 0 để kiểm tra dữ liệu.
        //
        // Không lọc theo khoảng ngày báo cáo vì đây
        // là số liệu tồn kho hiện tại.

        var data = await db.Medications

            .AsNoTracking()

            .AsSingleQuery()

            .Where(m => m.IsActive)

            .OrderBy(m => m.Name)

            .ThenBy(m => m.Id)

            .Select(m => new
            {
                m.Id,

                m.Name,

                m.Unit,

                m.Stock,

                m.Price,

                m.ReservedStock,

                // ==================== MEDICATION BATCHES ====================

                Batches = m.Batches

                    .OrderBy(b => b.Id)

                    .Select(b => new
                    {
                        b.Id,

                        b.BatchNumber,

                        b.ExpiryDate,

                        b.Stock
                    })

                    .ToList()
            })

            .ToListAsync(ct);

        // Chuyển dữ liệu sang Domain Report Rows
        // sau khi EF Core đã đọc dữ liệu.

        return data

            .Select(m => new MedicationStockRow(

                m.Id,

                m.Name,

                m.Unit,

                m.Stock,

                m.Price,

                m.ReservedStock,

                m.Batches

                    .Select(b =>
                        new MedicationBatchReportRow(

                            b.Id,

                            b.BatchNumber,

                            b.ExpiryDate,

                            b.Stock))

                    .ToList()))

            .ToList();
    }
}