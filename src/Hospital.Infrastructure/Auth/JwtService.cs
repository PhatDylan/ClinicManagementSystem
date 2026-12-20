using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

using Hospital.Application.Interfaces;

using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Hospital.Infrastructure.Auth;

public sealed class JwtService(IConfiguration configuration) : IJwtService
{
    public string GenerateToken(int userId, string username, IReadOnlyCollection<string> roles, int tokenVersion)
    {
        if (tokenVersion < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(tokenVersion));
        }

        var claims = new List<Claim>
        {
            new(
                JwtRegisteredClaimNames.Sub,
                userId.ToString()),

            new(
                ClaimTypes.NameIdentifier,
                userId.ToString()),

            new(
                ClaimTypes.Name,
                username),

            new(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString()),

            // ==================== TOKEN VERSION ====================

            new(
                "token_version",
                tokenVersion.ToString(
                    CultureInfo.InvariantCulture),
                ClaimValueTypes.Integer32)
        };

        claims.AddRange(
            roles.Select(role =>
                new Claim(ClaimTypes.Role, role)));

        var signingKey = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException(
                "Missing JWT signing key.");

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(signingKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        // ==================== EXPIRATION ====================

        var expirationMinutes = 60;

        if (int.TryParse(
                configuration["Jwt:AccessTokenMinutes"],
                out var configuredMinutes)
            && configuredMinutes > 0)
        {
            expirationMinutes = configuredMinutes;
        }

        var now = DateTime.UtcNow;

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            notBefore: now,
            expires: now.AddMinutes(expirationMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }
}