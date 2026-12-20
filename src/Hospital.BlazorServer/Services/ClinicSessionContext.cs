namespace Hospital.BlazorServer.Services;

public sealed class ClinicSessionContext
{
    public string SessionKey { get; } = Guid.NewGuid().ToString("N");
    
}
