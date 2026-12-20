using Hospital.Application.Interfaces;
using Hospital.Domain.Entities;
using Hospital.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Auth;

public sealed class AdminSeeder(IUserRepository userRepo, IPasswordHasher passwordHasher)
{
    public async Task SeedAsync(string username, string password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Trim().Length > 100 || string.IsNullOrWhiteSpace(password) || password.Length < 12)
        {
            throw new InvalidOperationException("Invalid Admin credentials.");
        }

        username = username.Trim();

        if (await userRepo.HasAdminAsync(ct))
        {
            throw new InvalidOperationException("Admin already exists.");
        }

        var existingUser = await userRepo.GetByUsernameAsync(username, ct);

        if (existingUser is not null)
        {
            throw new InvalidOperationException("Username already exists.");
        }

        var adminRole = await userRepo.GetAdminRoleAsync(ct);

        if (adminRole is null)
        {
            throw new InvalidOperationException("Admin Role not found. Check seed data.");
        }

        var user = new User
        {
            Username = username,
            PasswordHash = passwordHasher.Hash(password),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        user.UserRoles.Add(new UserRole
        {
            User = user,
            RoleId = adminRole.Id

        });

        await userRepo.AddAsync(user, ct);

        await userRepo.SaveChangesAsync(ct);
    }
}