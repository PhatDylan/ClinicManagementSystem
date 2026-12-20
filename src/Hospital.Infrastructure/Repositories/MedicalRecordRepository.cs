using System.Data;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class MedicalRecordRepository(HospitalDbContext db)
    : IMedicalRecordRepository
{
    // ==================== SUMMARY QUERY ====================

    private IQueryable<MedicalRecord> RecordQuery(
        bool tracking = true)
    {
        IQueryable<MedicalRecord> query = tracking
            ? db.MedicalRecords.AsTracking()
            : db.MedicalRecords.AsNoTracking();

        return query

            // Thông tin bệnh nhân.

            .Include(r => r.Appointment)
                .ThenInclude(a => a.Patient)

            // Thông tin bác sĩ.

            .Include(r => r.Appointment)
                .ThenInclude(a => a.Doctor)

            // Dịch vụ đăng ký trước.

            .Include(r => r.Appointment)
                .ThenInclude(a => a.RegisteredServices)
                    .ThenInclude(s => s.Service)

            // Lịch tái khám do bệnh án hiện tại chỉ định.

            .Include(r => r.FollowUpAppointment)

            // Dịch vụ đã chỉ định.

            .Include(r => r.ServiceOrders)
                .ThenInclude(o => o.Service)

            // Kết quả xét nghiệm.

            .Include(r => r.ServiceOrders)
                .ThenInclude(o => o.LabResult)

            // Đơn thuốc và danh mục thuốc.

            .Include(r => r.Prescription!)
                .ThenInclude(p => p.Details)
                    .ThenInclude(d => d.Medication)

            // Thông tin cấp phát thuốc.

            .Include(r => r.Prescription!)
                .ThenInclude(p => p.Details)
                    .ThenInclude(d => d.Dispensations)

            .AsSplitQuery();
    }

    // ==================== APPOINTMENT ====================

    public Task<Appointment?> GetAppointmentAsync(
        int appointmentId,
        CancellationToken ct = default)
    {
        return db.Appointments

            .AsTracking()

            .Include(a => a.Patient)

            .Include(a => a.Doctor)

            .Include(a => a.RegisteredServices)
                .ThenInclude(r => r.Service)

            .AsSplitQuery()

            .FirstOrDefaultAsync(
                a => a.Id == appointmentId, ct);
    }

    // ==================== GET BY ID ====================

    public Task<MedicalRecord?> GetByIdAsync(
        int id,
        CancellationToken ct = default)
    {
        return RecordQuery()

            .FirstOrDefaultAsync(
                r => r.Id == id, ct);
    }

    // ==================== GET BY APPOINTMENT ====================

    public Task<MedicalRecord?> GetByAppointmentIdAsync(
        int appointmentId,
        CancellationToken ct = default)
    {
        return RecordQuery()

            .FirstOrDefaultAsync(
                r => r.AppointmentId == appointmentId, ct);
    }

    // ==================== DOCTOR RECORDS ====================

    public Task<List<MedicalRecord>> GetDoctorRecordsAsync(
        int userId,
        CancellationToken ct = default)
    {
        return RecordQuery(tracking: false)

            .Where(r =>

                r.Appointment.Doctor.UserId == userId &&

                r.Appointment.Doctor.IsActive &&

                r.Appointment.Doctor.User != null &&

                r.Appointment.Doctor.User.IsActive &&

                r.Appointment.Doctor.User.UserRoles.Any(
                    ur => ur.Role.RoleName == "Doctor"))

            .OrderByDescending(
                r => r.Appointment.AppointmentDate)

            .ThenByDescending(r => r.Id)

            .ToListAsync(ct);
    }

    // ==================== PATIENT RECORDS ====================

    public Task<List<MedicalRecord>> GetPatientRecordsAsync(
        int userId,
        CancellationToken ct = default)
    {
        return RecordQuery(tracking: false)

            .Where(r =>

                r.Appointment.Patient.UserId == userId &&

                r.Appointment.Patient.User != null &&

                r.Appointment.Patient.User.IsActive &&

                r.Appointment.Patient.User.UserRoles.Any(
                    ur => ur.Role.RoleName == "Patient") &&

                r.Status == MedicalRecordStatus.Completed &&

                r.Appointment.Status == AppointmentStatus.Completed)

            .OrderByDescending(
                r => r.Appointment.AppointmentDate)

            .ThenByDescending(r => r.Id)

            .ToListAsync(ct);
    }

    // ==================== ASSIGNED DOCTOR ====================

    public Task<bool> IsAssignedDoctorAsync(
        int userId,
        int appointmentId,
        CancellationToken ct = default)
    {
        return db.Appointments

            .AsNoTracking()

            .AnyAsync(a =>

                a.Id == appointmentId &&

                a.Doctor.UserId == userId &&

                a.Doctor.IsActive &&

                a.Doctor.User != null &&

                a.Doctor.User.IsActive &&

                a.Doctor.User.UserRoles.Any(
                    ur => ur.Role.RoleName == "Doctor"),

                ct);
    }

    // ==================== PATIENT OWNER ====================

    public Task<bool> IsPatientOwnerAsync(
        int userId,
        int appointmentId,
        CancellationToken ct = default)
    {
        return db.Appointments

            .AsNoTracking()

            .AnyAsync(a =>

                a.Id == appointmentId &&

                a.Patient.UserId == userId &&

                a.Patient.User != null &&

                a.Patient.User.IsActive &&

                a.Patient.User.UserRoles.Any(
                    ur => ur.Role.RoleName == "Patient"),

                ct);
    }

    // ==================== ACTIVE LAB ORDERS ====================

    public Task<bool> HasActiveLabOrdersAsync(
        int medicalRecordId,
        CancellationToken ct = default)
    {
        return db.ServiceOrders

            .AsNoTracking()

            .AnyAsync(o =>

                o.MedicalRecordId == medicalRecordId &&

                o.Service.RequiresLabResult &&

                o.Status != ServiceOrderStatus.Cancelled,

                ct);
    }

    // ==================== PENDING LAB ORDERS ====================

    public Task<bool> HasPendingLabOrdersAsync(
        int medicalRecordId,
        CancellationToken ct = default)
    {
        return db.ServiceOrders

            .AsNoTracking()

            .AnyAsync(o =>

                o.MedicalRecordId == medicalRecordId &&

                o.Service.RequiresLabResult &&

                o.Status != ServiceOrderStatus.Cancelled &&

                (
                    o.Status != ServiceOrderStatus.Completed ||

                    o.LabResult == null ||

                    o.LabResult.Status != LabResultStatus.Confirmed
                ),

                ct);
    }

    // ==================== UNCONFIRMED PRESCRIPTION ====================

    public Task<bool> HasUnconfirmedPrescriptionAsync(
        int medicalRecordId,
        CancellationToken ct = default)
    {
        return db.Prescriptions

            .AsNoTracking()

            .AnyAsync(p =>

                p.MedicalRecordId == medicalRecordId &&

                p.Status == PrescriptionStatus.Draft,

                ct);
    }

    // ==================== PENDING SERVICE ORDERS ====================

    public Task<bool> HasPendingServiceOrdersAsync(
        int medicalRecordId,
        CancellationToken ct = default)
    {
        return db.ServiceOrders

            .AsNoTracking()

            .AnyAsync(o =>

                o.MedicalRecordId == medicalRecordId &&

                o.Status != ServiceOrderStatus.Completed &&

                o.Status != ServiceOrderStatus.Cancelled,

                ct);
    }

    // ==================== ADD ====================

    public async Task AddAsync(
        MedicalRecord record,
        CancellationToken ct = default)
    {
        await db.MedicalRecords.AddAsync(record, ct);
    }

    // ==================== SAVE ====================

    public async Task SaveChangesAsync(
        CancellationToken ct = default)
    {
        await db.SaveChangesAsync(ct);
    }

    // ==================== TRANSACTION ====================

    public async Task<T> InTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default)
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);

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