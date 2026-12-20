
using System.Data;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class ServiceOrderRepository(HospitalDbContext db) : IServiceOrderRepository
{
    public Task<MedicalRecord?> GetMedicalRecordAsync(int id, CancellationToken ct = default)
    {
        return db.MedicalRecords
            .Include(r => r.Appointment)
            .FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    public Task<Service?> GetServiceAsync(int id, CancellationToken ct = default)
    {
        return db.Services.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task AddOrderAsync(ServiceOrder order, CancellationToken ct = default)
    {
        await db.ServiceOrders.AddAsync(order, ct);
    }

    public Task<ServiceOrder?> GetOrderAsync(int id, CancellationToken ct = default)
    {
        return db.ServiceOrders
            .Include(o => o.Service)
            .Include(o => o.LabResult)
            .Include(o => o.MedicalRecord)
            .ThenInclude(m => m.Appointment)
            .FirstOrDefaultAsync(o => o.Id == id, ct);
    }

    public Task<List<ServiceOrder>> GetOrdersByRecordAsync(int medicalRecordId, CancellationToken ct = default)
    {
        return db.ServiceOrders.AsNoTracking()
            .Include(o => o.Service)
            .Where(o => o.MedicalRecordId == medicalRecordId)
            .OrderByDescending(o => o.OrderedAt)
            .ToListAsync(ct);
    }


    public Task<List<ServiceOrder>> GetPendingLabOrdersAsync(int technicianUserId, CancellationToken ct = default)
    {
        return db.ServiceOrders
            .AsNoTracking()
            .Include(o => o.Service)
            .Include(o => o.LabResult)
            .Where(o =>
                o.Service.RequiresLabResult &&

                o.MedicalRecord.Status ==
                    MedicalRecordStatus.Draft &&

                o.MedicalRecord.Appointment.Status ==
                    AppointmentStatus.InProgress &&

                (
                    // Chưa có kết quả.
                    o.Status == ServiceOrderStatus.Ordered

                    ||

                    // Kết quả đang làm dở của kỹ thuật viên.
                    (
                        o.Status == ServiceOrderStatus.InProgress &&
                        o.LabResult != null &&
                        o.LabResult.Status == LabResultStatus.Draft &&
                        o.LabResult.TechnicianUserId ==
                            technicianUserId
                    )
                ))
            .OrderBy(o => o.OrderedAt)
            .ToListAsync(ct);
    }


    public Task<bool> IsAssignedDoctorAsync(int actorUserId, int medicalRecordId, CancellationToken ct = default)
    {
        return db.MedicalRecords.AsNoTracking()
            .AnyAsync(m =>
                m.Id == medicalRecordId &&
                m.Appointment.Doctor.UserId == actorUserId &&
                m.Appointment.Doctor.IsActive &&
                m.Appointment.Doctor.User != null &&
                m.Appointment.Doctor.User.IsActive &&
                m.Appointment.Doctor.User.UserRoles.Any(
                    ur => ur.Role.RoleName == "Doctor"),
                ct);
    }

    public Task<bool> IsActiveTechnicianAsync(int userId, CancellationToken ct = default)
    {
        return db.Users.AsNoTracking()
            .AnyAsync(u =>
                u.Id == userId &&
                u.IsActive &&
                u.StaffProfile != null &&
                u.StaffProfile.IsActive &&
                u.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Technician"),
                ct);
    }


    public Task<bool> HasActiveOrderAsync(int medicalRecordId, int serviceId, CancellationToken ct = default)
    {
        return db.ServiceOrders
            .AnyAsync(o =>
                o.MedicalRecordId == medicalRecordId &&
                o.ServiceId == serviceId &&
                o.Status != ServiceOrderStatus.Cancelled, ct);
    }


    public Task<List<ServiceOrder>> GetDashboardLabOrdersAsync(DateTime fromUtc, DateTime toUtc, int technicianUserId, CancellationToken ct = default)
    {
        return db.ServiceOrders
            .AsNoTracking()

            .Include(o => o.Service)

            .Include(o => o.LabResult)

            .Include(o => o.MedicalRecord)
                .ThenInclude(m => m.Appointment)
                    .ThenInclude(a => a.Patient)

            .Include(o => o.MedicalRecord)
                .ThenInclude(m => m.Appointment)
                    .ThenInclude(a => a.Doctor)

            .Where(o =>
                o.Service.RequiresLabResult &&

                (
                    // Những chỉ định được tạo hôm nay.
                    (
                        o.OrderedAt >= fromUtc &&
                        o.OrderedAt < toUtc
                    )

                    ||

                    // Những công việc chưa hoàn thành,
                    // kể cả chỉ định của ngày trước.
                    (
                        o.MedicalRecord.Status ==
                            MedicalRecordStatus.Draft &&

                        o.MedicalRecord.Appointment.Status ==
                            AppointmentStatus.InProgress &&

                        (
                            o.Status == ServiceOrderStatus.Ordered

                            ||

                            (
                                o.Status ==
                                    ServiceOrderStatus.InProgress &&

                                o.LabResult != null &&

                                o.LabResult.Status ==
                                    LabResultStatus.Draft &&

                                o.LabResult.TechnicianUserId ==
                                    technicianUserId
                            )
                        )
                    )
                ))

            .AsSplitQuery()
            .ToListAsync(ct);
    }


    public Task<int> CountConfirmedResultsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        return db.LabResults
            .AsNoTracking()
            .CountAsync(r =>
                r.Status == LabResultStatus.Confirmed &&
                r.ConfirmedAt.HasValue &&
                r.ConfirmedAt.Value >= fromUtc &&
                r.ConfirmedAt.Value < toUtc,
                ct);
    }



    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        await db.SaveChangesAsync(ct);
    }


    public async Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var result = await action(ct);

        await transaction.CommitAsync(ct);

        return result;
    }
}