using System.Data;
using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;
using Hospital.Domain.Enums;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Hospital.Domain.Common;

namespace Hospital.Infrastructure.Repositories;

public sealed class BillingRepository(
    HospitalDbContext db
) : IBillingRepository
{
    // =====================================================
    // GET APPOINTMENT FOR BILLING
    // =====================================================

    public Task<Appointment?> GetAppointmentForBillingAsync(
        int appointmentId,
        CancellationToken ct = default)
    {
        return db.Appointments

            .AsNoTracking()

            // Thông tin bệnh nhân.

            .Include(a => a.Patient)

            // Thông tin bác sĩ.

            .Include(a => a.Doctor)

            // Hồ sơ khám và các dịch vụ.

            .Include(a => a.MedicalRecord!)
                .ThenInclude(m => m.ServiceOrders)
                    .ThenInclude(o => o.Service)

            // Đơn thuốc và thông tin thuốc.

            .Include(a => a.MedicalRecord!)
                .ThenInclude(m => m.Prescription!)
                    .ThenInclude(p => p.Details)
                        .ThenInclude(d => d.Medication)

            // Lịch sử cấp phát thuốc.

            .Include(a => a.MedicalRecord!)
                .ThenInclude(m => m.Prescription!)
                    .ThenInclude(p => p.Details)
                        .ThenInclude(d => d.Dispensations)

            .AsSplitQuery()

            .FirstOrDefaultAsync(
                a => a.Id == appointmentId,
                ct);
    }

    // =====================================================
    // INVOICE QUERY
    // =====================================================

    private IQueryable<Invoice> InvoiceQuery(
        bool tracking = true)
    {
        IQueryable<Invoice> query = tracking

            ? db.Invoices.AsTracking()

            : db.Invoices.AsNoTracking();

        return query

            // Appointment chứa PreviousMedicalRecordId,
            // IsFreeFollowUp và các thông tin tái khám.

            .Include(i => i.Appointment)

            .Include(i => i.Details)

            .Include(i => i.Payments)

            .AsSplitQuery();
    }

    // =====================================================
    // GET INVOICE BY ID
    // =====================================================

    public Task<Invoice?> GetInvoiceAsync(
        int invoiceId,
        CancellationToken ct = default)
    {
        // Sử dụng tracking vì nghiệp vụ PayCash
        // cần cập nhật trạng thái Invoice.

        return InvoiceQuery()

            .FirstOrDefaultAsync(
                i => i.Id == invoiceId,
                ct);
    }

    // =====================================================
    // GET INVOICE BY APPOINTMENT
    // =====================================================

    public Task<Invoice?> GetInvoiceByAppointmentAsync(
        int appointmentId,
        CancellationToken ct = default)
    {
        return InvoiceQuery(tracking: false)

            .FirstOrDefaultAsync(
                i => i.AppointmentId == appointmentId,
                ct);
    }

    // =====================================================
    // PATIENT INVOICES
    // =====================================================

    public Task<List<Invoice>> GetPatientInvoicesAsync(
        int patientUserId,
        CancellationToken ct = default)
    {
        return InvoiceQuery(tracking: false)

            .Where(i =>

                i.Appointment.Patient.UserId ==
                    patientUserId &&

                i.Appointment.Patient.User != null &&

                i.Appointment.Patient.User.IsActive &&

                i.Appointment.Patient.User.UserRoles.Any(
                    ur => ur.Role.RoleName == "Patient"))

            .OrderByDescending(i => i.CreatedAt)

            .ThenByDescending(i => i.Id)

            .ToListAsync(ct);
    }

    // =====================================================
    // RECEPTIONIST AUTHORIZATION
    // =====================================================

    public Task<bool> IsActiveReceptionistAsync(
        int userId,
        CancellationToken ct = default)
    {
        return db.Users

            .AsNoTracking()

            .AnyAsync(u =>

                u.Id == userId &&

                u.IsActive &&

                u.StaffProfile != null &&

                u.StaffProfile.IsActive &&

                u.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Receptionist"),

                ct);
    }

    // =====================================================
    // INVOICE READ AUTHORIZATION
    // =====================================================

    public Task<bool> CanReadInvoiceAsync(
        int userId,
        int invoiceId,
        CancellationToken ct = default)
    {
        return db.Invoices

            .AsNoTracking()

            .AnyAsync(i =>

                i.Id == invoiceId &&

                (
                    // ==================== RECEPTIONIST ====================

                    db.Users.Any(u =>

                        u.Id == userId &&

                        u.IsActive &&

                        u.StaffProfile != null &&

                        u.StaffProfile.IsActive &&

                        u.UserRoles.Any(ur =>
                            ur.Role.RoleName == "Receptionist"))

                    ||

                    // ==================== PATIENT OWNER ====================

                    (
                        i.Appointment.Patient.UserId ==
                            userId &&

                        i.Appointment.Patient.User != null &&

                        i.Appointment.Patient.User.IsActive &&

                        i.Appointment.Patient.User.UserRoles.Any(
                            ur => ur.Role.RoleName == "Patient")
                    )
                ),

                ct);
    }

    // =====================================================
    // ADD INVOICE
    // =====================================================

    public async Task AddInvoiceAsync(
        Invoice invoice,
        CancellationToken ct = default)
    {
        await db.Invoices.AddAsync(
            invoice,
            ct);
    }

    // =====================================================
    // ADD PAYMENT
    // =====================================================

    public async Task AddPaymentAsync(
        Payment payment,
        CancellationToken ct = default)
    {
        await db.Payments.AddAsync(
            payment,
            ct);
    }

    // =====================================================
    // SAVE CHANGES
    // =====================================================

    public Task SaveChangesAsync(
        CancellationToken ct = default)
    {
        return db.SaveChangesAsync(ct);
    }

    // =====================================================
    // PENDING INVOICE APPOINTMENTS
    // =====================================================

    public async Task<List<PendingInvoiceAppointmentReadModel>>
        GetPendingInvoiceAppointmentsAsync(
            CancellationToken ct = default)
    {
        var appointments = await db.Appointments

            .AsNoTracking()

            .Include(a => a.Patient)

            .Include(a => a.MedicalRecord!)
                .ThenInclude(m => m.ServiceOrders)
                    .ThenInclude(o => o.Service)

            .Include(a => a.MedicalRecord!)
                .ThenInclude(m => m.Prescription!)
                    .ThenInclude(p => p.Details)
                        .ThenInclude(d => d.Dispensations)

            .Where(a =>

                // ==================== COMPLETED ====================

                a.Status == AppointmentStatus.Completed &&

                a.MedicalRecord != null &&

                a.MedicalRecord.Status ==
                    MedicalRecordStatus.Completed &&

                // ==================== FOLLOW-UP ====================

                // Khám thông thường không cần thông tin
                // xác nhận tái khám.
                //
                // Lịch tái khám phải được xác nhận
                // và Check-in trước đó.

                (
                    a.PreviousMedicalRecordId == null ||

                    (
                        a.FollowUpConfirmedAt != null &&

                        a.CheckedInAt != null
                    )
                ) &&

                // ==================== NO INVOICE ====================

                !db.Invoices.Any(i =>
                    i.AppointmentId == a.Id) &&

                // ==================== COMPLETED SERVICES ====================

                !a.MedicalRecord.ServiceOrders.Any(o =>

                    o.Status != ServiceOrderStatus.Completed &&

                    o.Status != ServiceOrderStatus.Cancelled) &&

                // ==================== PRESCRIPTION STATUS ====================

                (
                    // Trường hợp 1:
                    // Không kê đơn thuốc.

                    a.MedicalRecord.Prescription == null

                    ||

                    // Trường hợp 2:
                    // Đơn thuốc đã hủy và chưa từng cấp phát.

                    (
                        a.MedicalRecord.Prescription.Status ==
                            PrescriptionStatus.Cancelled &&

                        !a.MedicalRecord.Prescription.Details.Any(d =>
                            d.Dispensations.Any())
                    )

                    ||

                    // Trường hợp 3:
                    // Đơn thuốc đã xác nhận và cấp phát đủ.

                    (
                        a.MedicalRecord.Prescription.Status ==
                            PrescriptionStatus.Confirmed &&

                        a.MedicalRecord.Prescription.Details.Any() &&

                        !a.MedicalRecord.Prescription.Details.Any(d =>

                            d.Quantity <= 0 ||

                            (
                                d.Dispensations.Sum(
                                    x => (long?)x.QuantityDispensed)
                                        ?? 0L
                            ) != d.Quantity)
                    )
                )
            )

            .AsSplitQuery()

            .OrderByDescending(a => a.Id)

            .ToListAsync(ct);

        // =====================================================
        // MAP PENDING APPOINTMENTS
        // =====================================================

        var result = appointments

            .Select(a => new PendingInvoiceAppointmentReadModel
            {
                AppointmentId = a.Id,

                PatientName = a.Patient.FullName,

                PatientPhone = a.Patient.Phone ?? "",

                // Entity hiện tại chưa có CompletedAt.
                // Không sử dụng CreatedAt hoặc AppointmentDate
                // thay thế sai ý nghĩa.

                CompletedAt = null,

                ServiceNames = a.MedicalRecord!

                    .ServiceOrders

                    .Where(o =>
                        o.Status ==
                            ServiceOrderStatus.Completed)

                    .Select(o => o.Service.Name)

                    .ToList()
            })

            .ToList();

        return result;
    }

    // =====================================================
    // DAILY PAYMENTS
    // =====================================================

    public Task<List<Payment>> GetDailyPaymentsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken ct = default)
    {
        return db.Payments

            .AsNoTracking()

            .Where(p =>

                p.PaidAt >= fromUtc &&

                p.PaidAt < toUtc)

            .OrderByDescending(p => p.PaidAt)

            .ThenByDescending(p => p.Id)

            .ToListAsync(ct);
    }

    // =====================================================
    // ALL RECEPTIONIST INVOICES
    // =====================================================

    public async Task<List<ReceptionistInvoiceReadModel>>
        GetReceptionistInvoicesAsync(
            CancellationToken ct = default)
    {
        var query =

            from invoice in db.Invoices.AsNoTracking()

            join appointment in db.Appointments.AsNoTracking()

                on invoice.AppointmentId equals appointment.Id

            select new ReceptionistInvoiceReadModel
            {
                Id = invoice.Id,

                AppointmentId = invoice.AppointmentId,

                PatientName =
                    appointment.Patient.FullName,

                PatientPhone =
                    appointment.Patient.Phone ?? "",

                TotalAmount =
                    invoice.TotalAmount,

                PaidAmount =
                    invoice.Payments.Sum(
                        p => (decimal?)p.Amount) ?? 0m,

                Status = invoice.Status,

                CreatedAt = invoice.CreatedAt
            };

        return await query

            .OrderByDescending(x => x.CreatedAt)

            .ThenByDescending(x => x.Id)

            .ToListAsync(ct);
    }

    // =====================================================
    // TRANSACTION
    // =====================================================

    public async Task<T> InTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default)
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                ct);

        try
        {
            var result = await action(ct);

            await transaction.CommitAsync(ct);

            return result;
        }
        catch
        {
            await transaction.RollbackAsync(
                CancellationToken.None);

            throw;
        }
    }
}