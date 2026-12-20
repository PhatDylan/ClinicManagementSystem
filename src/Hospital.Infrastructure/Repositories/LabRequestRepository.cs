
using System.Data;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class LabRequestRepository(HospitalDbContext db)
    : ILabRequestRepository
{
    // =====================================================
    // CHECK ROLES
    // =====================================================

    public Task<bool> IsActiveAdminAsync(
        int userId,
        CancellationToken ct = default)
    {
        return db.Users
            .AsNoTracking()
            .AnyAsync(u =>
                u.Id == userId &&
                u.IsActive &&
                u.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Admin"),
                ct);
    }

    public Task<bool> IsActiveTechnicianAsync(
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
                    ur.Role.RoleName == "Technician"),
                ct);
    }

    public Task<bool> IsAssignedDoctorAsync(
        int userId,
        int medicalRecordId,
        CancellationToken ct = default)
    {
        return db.MedicalRecords
            .AsNoTracking()
            .AnyAsync(r =>
                r.Id == medicalRecordId &&
                r.Appointment.Doctor.UserId == userId &&
                r.Appointment.Doctor.IsActive &&
                r.Appointment.Doctor.User != null &&
                r.Appointment.Doctor.User.IsActive &&
                r.Appointment.Doctor.User.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Doctor"),
                ct);
    }

    // =====================================================
    // LAB PACKAGES
    // =====================================================

    public Task<List<LabPackage>> GetActivePackagesAsync(
        CancellationToken ct = default)
    {
        return db.LabPackages
            .AsNoTracking()
            .Include(p => p.Items)
                .ThenInclude(i => i.Service)
            .Where(p =>
                p.IsActive &&
                p.Items.Any() &&
                p.Items.All(i =>
                    i.Service.IsActive &&
                    i.Service.RequiresLabResult &&
                    i.Service.Category ==
                        ServiceCategory.Laboratory))
            .OrderBy(p => p.Name)
            .ToListAsync(ct);
    }

    public Task<LabPackage?> GetPackageAsync(
        int packageId,
        CancellationToken ct = default)
    {
        return db.LabPackages
            .Include(p => p.Items)
                .ThenInclude(i => i.Service)
            .FirstOrDefaultAsync(
                p => p.Id == packageId,
                ct);
    }

    public Task<bool> PackageNameExistsAsync(
        string name,
        CancellationToken ct = default)
    {
        return db.LabPackages
            .AsNoTracking()
            .AnyAsync(p => p.Name == name, ct);
    }

    public async Task AddPackageAsync(
        LabPackage package,
        CancellationToken ct = default)
    {
        await db.LabPackages.AddAsync(package, ct);
    }

    // =====================================================
    // MEDICAL RECORD
    // =====================================================

    public Task<MedicalRecord?> GetMedicalRecordAsync(
        int medicalRecordId,
        CancellationToken ct = default)
    {
        return db.MedicalRecords
            .AsNoTracking()
            .Include(r => r.Appointment)
                .ThenInclude(a => a.Patient)
            .FirstOrDefaultAsync(
                r => r.Id == medicalRecordId,
                ct);
    }

    // =====================================================
    // SERVICES
    // =====================================================

    public Task<List<Service>> GetServicesAsync(
        IEnumerable<int> serviceIds,
        CancellationToken ct = default)
    {
        var ids = serviceIds
            .Distinct()
            .ToArray();

        return db.Services
            .AsNoTracking()
            .Where(s => ids.Contains(s.Id))
            .ToListAsync(ct);
    }

    public Task<bool> HasActiveOrdersAsync(
        int medicalRecordId,
        IEnumerable<int> serviceIds,
        CancellationToken ct = default)
    {
        var ids = serviceIds
            .Distinct()
            .ToArray();

        return db.ServiceOrders
            .AsNoTracking()
            .AnyAsync(o =>
                o.MedicalRecordId == medicalRecordId &&
                ids.Contains(o.ServiceId) &&
                o.Status != ServiceOrderStatus.Cancelled,
                ct);
    }

    // =====================================================
    // REQUEST QUERY
    // =====================================================

    private IQueryable<LabRequest> RequestQuery()
    {
        return db.LabRequests
            .AsNoTracking()
            .Include(r => r.LabPackage)
            .Include(r => r.MedicalRecord)
                .ThenInclude(m => m.Appointment)
                    .ThenInclude(a => a.Patient)
            .Include(r => r.ServiceOrders)
                .ThenInclude(o => o.Service)
            .AsSplitQuery();
    }

    // =====================================================
    // CREATE REQUEST
    // =====================================================

    public async Task AddRequestAsync(
        LabRequest request,
        CancellationToken ct = default)
    {
        await db.LabRequests.AddAsync(request, ct);
    }

    // =====================================================
    // GET REQUESTS
    // =====================================================

    public Task<LabRequest?> GetRequestByIdAsync(
        int requestId,
        CancellationToken ct = default)
    {
        return RequestQuery()
            .FirstOrDefaultAsync(
                r => r.Id == requestId,
                ct);
    }

    public Task<LabRequest?> GetRequestByKeyAsync(
        Guid requestKey,
        CancellationToken ct = default)
    {
        return RequestQuery()
            .FirstOrDefaultAsync(
                r => r.RequestKey == requestKey,
                ct);
    }

    public Task<List<LabRequest>> GetRequestsByRecordAsync(
        int medicalRecordId,
        CancellationToken ct = default)
    {
        return RequestQuery()
            .Where(r =>
                r.MedicalRecordId == medicalRecordId)
            .OrderByDescending(r => r.RequestedAt)
            .ThenByDescending(r => r.Id)
            .ToListAsync(ct);
    }

    // =====================================================
    // SAVE
    // =====================================================

    public Task SaveChangesAsync(
        CancellationToken ct = default)
    {
        return db.SaveChangesAsync(ct);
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
