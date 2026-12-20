using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Hospital.Infrastructure.Persistence;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Api.Hubs;

[Authorize(Roles = "Admin, Receptionist, Doctor, Technician, Pharmacist, Patient")]
public sealed class ClinicRealtimeHub(ClinicSessionRegistry registry, HospitalDbContext db) : Hub
{
    // ==================== ROLE GROUPS ====================

    public const string AdminsGroup = "admins";

    public const string ReceptionistsGroup = "receptionists";

    public const string DoctorsGroup = "doctors";

    public const string TechniciansGroup = "technicians";

    public const string PharmacistsGroup = "pharmacists";

    public const string PatientsGroup = "patients";

    public static string UserGroup(int userId)
        => $"users:{userId}";

    private static readonly (string Role, string Group)[] RoleGroups =
    [
        ("Admin", AdminsGroup),

        ("Receptionist", ReceptionistsGroup),

        ("Doctor", DoctorsGroup),

        ("Technician", TechniciansGroup),

        ("Pharmacist", PharmacistsGroup),

        ("Patient", PatientsGroup)
    ];

    // =====================================================
    // CONNECTED
    // =====================================================

    public override async Task OnConnectedAsync()
    {
        var user = Context.User;

        if (user?.Identity?.IsAuthenticated != true)
        {
            Context.Abort();
            return;
        }

        // ==================== USER ID ====================

        var userIdValue =
            user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(
                userIdValue,
                out var userId)
            || userId <= 0)
        {
            Context.Abort();
            return;
        }

        // ==================== TOKEN VERSION ====================

        var tokenVersionValue =
            user.FindFirstValue("token_version");

        if (!int.TryParse(
                tokenVersionValue,
                out var tokenVersion)
            || tokenVersion < 0)
        {
            Context.Abort();
            return;
        }

        // ==================== SESSION KEY ====================

        var sessionKey = Context.GetHttpContext()?
            .Request.Query["sessionKey"].ToString();

        if (!Guid.TryParse(
                sessionKey,
                out var parsed)
            || parsed == Guid.Empty)
        {
            Context.Abort();
            return;
        }

        Context.Items["sessionKey"] =
            parsed.ToString("N");

        Context.Items["tokenVersion"] =
            tokenVersion;

        // ==================== REGISTER CONNECTION ====================

        var connectionContext = Context;

        registry.Register(
            Context.ConnectionId,
            userId,
            tokenVersion,
            connectionContext.Abort);

        try
        {
            // Kiểm tra lại Database khi kết nối Hub.

            var valid = await db.Users
                .AsNoTracking()
                .AnyAsync(u =>
                    u.Id == userId &&
                    u.IsActive &&
                    u.TokenVersion == tokenVersion,
                    Context.ConnectionAborted);

            if (!valid)
            {
                registry.Abort(Context.ConnectionId);
                return;
            }

            // ==================== JOIN ROLE GROUPS ====================

            foreach (var (role, group) in RoleGroups)
            {
                if (user.IsInRole(role))
                {
                    await Groups.AddToGroupAsync(
                        Context.ConnectionId,
                        group,
                        Context.ConnectionAborted);
                }
            }

            // ==================== JOIN USER GROUP ====================

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                UserGroup(userId),
                Context.ConnectionAborted);

            await base.OnConnectedAsync();
        }
        catch
        {
            registry.Remove(Context.ConnectionId);

            Context.Abort();

            throw;
        }
    }

    // =====================================================
    // DISCONNECTED
    // =====================================================

    public override async Task OnDisconnectedAsync(
        Exception? exception)
    {
        registry.Remove(
            Context.ConnectionId);

        await base.OnDisconnectedAsync(exception);
    }
}