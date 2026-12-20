namespace Hospital.Application.Interfaces;

public interface IJwtService
{
    string GenerateToken(int userId, string username, IReadOnlyCollection<string> roles, int tokenVersion);
    
}