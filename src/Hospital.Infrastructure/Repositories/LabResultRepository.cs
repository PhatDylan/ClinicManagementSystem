using System.Data;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class LabResultRepository(HospitalDbContext db) : ILabResultRepository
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

    public Task<LabResult?> GetResultAsync(int id, CancellationToken ct = default)
    {
        return ResultQuery()
            .FirstOrDefaultAsync(r => r.Id == id, ct);
    }
    public Task<ServiceOrder?> GetOrderAsync(int id, CancellationToken ct = default)
    {
        return db.ServiceOrders
            .Include(o => o.Service)
            .Include(o => o.MedicalRecord)
                .ThenInclude(m => m.Appointment)
            .FirstOrDefaultAsync(o => o.Id == id, ct);
    }


    public Task<LabResult?> GetResultByOrderAsync(int orderId, CancellationToken ct = default)
    {
        return ResultQuery()
            .FirstOrDefaultAsync(
                r => r.ServiceOrderId == orderId, ct);
    }

    private IQueryable<LabResult> ResultQuery()
    {
        return db.LabResults
            .Include(r => r.ServiceOrder)
                .ThenInclude(o => o.Service)
            .Include(r => r.ServiceOrder)
                .ThenInclude(o => o.MedicalRecord)
                    .ThenInclude(m => m.Appointment);
    }


    public Task<List<LabResult>> GetDoctorResultsAsync(int doctorUserId, CancellationToken ct = default)
    {
        return ResultQuery().AsNoTracking()
            .Where(r =>
                r.Status == LabResultStatus.Confirmed &&
                r.ServiceOrder.MedicalRecord
                    .Appointment.Doctor.UserId == doctorUserId &&
                r.ServiceOrder.MedicalRecord
                    .Appointment.Doctor.IsActive &&
                r.ServiceOrder.MedicalRecord
                    .Appointment.Doctor.User != null &&
                r.ServiceOrder.MedicalRecord
                    .Appointment.Doctor.User.IsActive &&
                r.ServiceOrder.MedicalRecord
                    .Appointment.Doctor.User.UserRoles.Any(
                        ur => ur.Role.RoleName == "Doctor"))
            .OrderByDescending(r => r.ConfirmedAt)
            .ToListAsync(ct);
    }

    public Task<List<LabResult>> GetPatientResultsAsync(int patientUserId, CancellationToken ct = default)
    {
        return ResultQuery().AsNoTracking()
            .Where(r =>
                r.Status == LabResultStatus.Confirmed &&
                r.ServiceOrder.Status ==
                    ServiceOrderStatus.Completed &&
                r.ServiceOrder.MedicalRecord.Status ==
                    MedicalRecordStatus.Completed &&
                r.ServiceOrder.MedicalRecord
                    .Appointment.Patient.UserId == patientUserId &&
                r.ServiceOrder.MedicalRecord
                    .Appointment.Patient.User != null &&
                r.ServiceOrder.MedicalRecord
                    .Appointment.Patient.User.IsActive &&
                r.ServiceOrder.MedicalRecord
                    .Appointment.Patient.User.UserRoles.Any(
                        ur => ur.Role.RoleName == "Patient"))
            .OrderByDescending(r => r.ConfirmedAt)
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

    public Task<bool> IsActiveTechnicianAsync(int userId,CancellationToken ct = default)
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

    public async Task AddResultAsync(LabResult result, CancellationToken ct = default)
    {
        await db.LabResults.AddAsync(result, ct);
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