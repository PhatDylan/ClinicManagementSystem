using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Hospital.Api.Hubs;
using Hospital.Application.Common;
using Hospital.Domain.Common;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/chat/presence")]
[Authorize(
    Roles = "Patient,Receptionist",
    Policy = "Permission:chat.read")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
    
public sealed class ChatPresenceController(
    ClinicSessionRegistry registry,
    HospitalDbContext db,
    IChatRepository chatRepository
) : ControllerBase
{
    // ==================== PATIENT VIEW ====================

    [HttpGet("receptionists")]
    [Authorize(Roles = "Patient")]
    public async Task<IActionResult> GetReceptionistPresence(
        CancellationToken ct)
    {
        var actor = GetActor(ChatSenderRole.Patient);

        if (actor is null)
            return Unauthorized();

        if (!await chatRepository.HasAccessAsync(
                actor, "chat.read", ct))
        {
            return Forbid();
        }

        var sessions = registry.Snapshot();

        var ids = sessions

            .Select(x => x.UserId)

            .Distinct()

            .ToArray();

        var users = await db.Users

            .AsNoTracking()

            .Where(u =>
                ids.Contains(u.Id) &&
                u.IsActive &&
                u.StaffProfile != null &&
                u.StaffProfile.IsActive &&
                u.UserRoles.Any(ur =>
                    ur.Role.RoleName == "Receptionist"))

            .Select(u => new
            {
                u.Id,
                u.TokenVersion
            })

            .ToListAsync(ct);

        var isOnline = users.Any(u =>
            sessions.Any(s =>
                s.UserId == u.Id &&
                s.TokenVersion == u.TokenVersion));

        return Ok(
            ApiResponse<ChatPresenceDto>.Ok(
                new ChatPresenceDto
                {
                    IsOnline = isOnline
                },
                "Lấy trạng thái kết nối thành công."));
    }

    // ==================== RECEPTIONIST VIEW ====================

    [HttpGet("patients/{patientId:int}")]
    [Authorize(Roles = "Receptionist")]
    public async Task<IActionResult> GetPatientPresence(
        int patientId,
        CancellationToken ct)
    {
        var actor = GetActor(
            ChatSenderRole.Receptionist);

        if (actor is null)
            return Unauthorized();

        if (!await chatRepository.HasAccessAsync(
                actor, "chat.read", ct))
        {
            return Forbid();
        }

        var patient = await db.Patients

            .AsNoTracking()

            .Where(p => p.Id == patientId)

            .Select(p => new
            {
                p.UserId,

                IsActive =
                    p.User != null &&
                    p.User.IsActive &&
                    p.User.UserRoles.Any(ur =>
                        ur.Role.RoleName == "Patient"),

                TokenVersion = p.User != null
                    ? p.User.TokenVersion
                    : -1
            })

            .FirstOrDefaultAsync(ct);

        if (patient is null)
        {
            return NotFound(
                ApiResponse<ChatPresenceDto>.Fail(
                    "Không tìm thấy bệnh nhân.",
                    404));
        }

        var online =
            patient.IsActive &&
            patient.UserId.HasValue &&
            registry.Snapshot().Any(s =>
                s.UserId == patient.UserId.Value &&
                s.TokenVersion == patient.TokenVersion);

        return Ok(
            ApiResponse<ChatPresenceDto>.Ok(
                new ChatPresenceDto
                {
                    IsOnline = online
                },
                "Lấy trạng thái kết nối thành công."));
    }

    // ==================== CURRENT ACTOR ====================

    private ChatActor? GetActor(
        ChatSenderRole role)
    {
        var roleName = role == ChatSenderRole.Patient
            ? "Patient"
            : "Receptionist";

        if (!User.IsInRole(roleName))
            return null;

        var userIdValue =
            User.FindFirstValue(
                ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(
                JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(
                userIdValue,
                out var userId) ||
            userId <= 0)
        {
            return null;
        }

        if (!int.TryParse(
                User.FindFirstValue("token_version"),
                out var tokenVersion) ||
            tokenVersion < 0)
        {
            return null;
        }

        return new ChatActor(
            userId,
            tokenVersion,
            role);
    }

    public sealed class ChatPresenceDto
    {
        public bool IsOnline { get; set; }
    }
}