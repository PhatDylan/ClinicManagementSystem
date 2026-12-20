namespace Hospital.Domain.Interfaces;

public interface IServiceRepository
{
    Task<bool> NameExistsAsync(string name, int? excludeServiceId = null);

    Task<bool> HasReferencesAsync(int serviceId);
}
