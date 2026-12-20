using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class ServiceRepository(HospitalDbContext db) : IServiceRepository
{

    public Task<bool> NameExistsAsync(string name, int? excludeServiceId = null)
    {
        var normalizedName = name.Trim().ToUpperInvariant();

        return db.Services
            .AsNoTracking()
            .AnyAsync(s =>
                s.IsActive &&
                s.Name.ToUpper() == normalizedName &&
                (
                    !excludeServiceId.HasValue ||
                    s.Id != excludeServiceId.Value
                ));
    }


    public async Task<bool> HasReferencesAsync(int serviceId)
    {

        var usedInOrders = await db.ServiceOrders
            .AsNoTracking()
            .AnyAsync(o => o.ServiceId == serviceId);

        if (usedInOrders)
            return true;

        var usedInPackages = await db.LabPackageItems
            .AsNoTracking()
            .AnyAsync(x => x.ServiceId == serviceId);

        if (usedInPackages)
            return true;

        return false;
    }

}
