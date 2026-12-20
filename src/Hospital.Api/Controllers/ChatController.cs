using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Hospital.Api.Hubs;

using Hospital.Application.Chat;
using Hospital.Application.Common;

using Hospital.Domain.Common;
using Hospital.Domain.Enums;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Patient,Receptionist", Policy = "Permission:chat.read")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]

public sealed class ChatController(IChatService service, IHubContext<ClinicRealtimeHub> hub, ILogger<ChatController> logger) : ControllerBase
{
    // =====================================================
    // RESPONSE HELPER
    // =====================================================

    private ObjectResult ToActionResult<T>(
        ApiResponse<T> response)
    {
        return StatusCode(
            response.StatusCode,
            response);
    }

    // =====================================================
    // CURRENT ACTOR
    // =====================================================

    private ChatActor? CurrentActor(
        ChatSenderRole expectedRole)
    {
        if (User.Identity?.IsAuthenticated != true)
            return null;

        var roleName = expectedRole switch
        {
            ChatSenderRole.Patient => "Patient",

            ChatSenderRole.Receptionist => "Receptionist",

            _ => ""
        };

        if (string.IsNullOrWhiteSpace(roleName) ||

            !User.IsInRole(roleName))
        {
            return null;
        }

        // ==================== USER ID ====================

        var userIdValue =
            User.FindFirstValue(
                ClaimTypes.NameIdentifier)

            ?? User.FindFirstValue(
                JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(
                userIdValue,
                out var userId)

            || userId <= 0)
        {
            return null;
        }

        // ==================== TOKEN VERSION ====================

        var tokenVersionValue =
            User.FindFirstValue("token_version");

        if (!int.TryParse(
                tokenVersionValue,
                out var tokenVersion)

            || tokenVersion < 0)
        {
            return null;
        }

        return new ChatActor(
            userId,
            tokenVersion,
            expectedRole);
    }

    // =====================================================
    // READ ACTION WRAPPER
    // =====================================================

    private async Task<IActionResult> ExecuteAsync<T>(
        ChatSenderRole role,
        Func<ChatActor, Task<ApiResponse<T>>> action)
    {
        var actor = CurrentActor(role);

        if (actor is null)
        {
            return ToActionResult(
                ApiResponse<T>.Fail(
                    "Phiên đăng nhập không hợp lệ.",
                    401));
        }

        var response = await action(actor);

        return ToActionResult(response);
    }

    // =====================================================
    // MUTATION ACTION WRAPPER
    // =====================================================

    private async Task<IActionResult> MutateAsync(
        ChatSenderRole role,
        Func<ChatActor,
            Task<ApiResponse<ChatMutationDto>>> action)
    {
        var actor = CurrentActor(role);

        if (actor is null)
        {
            return ToActionResult(
                ApiResponse<ChatMutationDto>.Fail(
                    "Phiên đăng nhập không hợp lệ.",
                    401));
        }

        var response = await action(actor);

        if (response.StatusCode >= 200 &&

            response.StatusCode < 300 &&

            response.Data is { } data)
        {
            // Chỉ phát Event khi thực sự có
            // tin nhắn mới hoặc trạng thái đọc thay đổi.

            if (data.Message is not null ||
                data.MarkedCount > 0)
            {
                await PublishChatChangedAsync(data);
            }
        }

        return ToActionResult(response);
    }

    // =====================================================
    // SIGNALR
    // =====================================================

    private async Task PublishChatChangedAsync(
        ChatMutationDto result)
    {
        var groups = new HashSet<string>(
            StringComparer.Ordinal)
        {
            ClinicRealtimeHub.ReceptionistsGroup
        };

        // Chỉ thông báo tài khoản bệnh nhân
        // sở hữu cuộc trò chuyện.

        if (result.PatientUserId is > 0)
        {
            groups.Add(
                ClinicRealtimeHub.UserGroup(
                    result.PatientUserId.Value));
        }

        var sessionKey = NormalizeSessionKey(
            Request.Headers["X-Session-Key"].ToString());

        try
        {
            // Không phụ thuộc RequestAborted sau khi
            // Database đã lưu tin nhắn thành công.
            // Giới hạn thời gian gửi thông báo.

            using var timeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(3));

            await hub.Clients

                .Groups(groups.ToArray())

                .SendAsync(
                    "ChatChanged",
                    sessionKey,
                    timeout.Token);
        }
        catch (Exception ex)
        {
            // Không trả nghiệp vụ gửi tin nhắn thất bại
            // chỉ vì SignalR không gửi được Event.

            // Không ghi nội dung tin nhắn vào Log.

            logger.LogWarning(
                ex,
                "Không gửi được sự kiện ChatChanged.");
        }
    }

    private static string NormalizeSessionKey(
        string? value)
    {
        return Guid.TryParse(
                value,
                out var guid)

            && guid != Guid.Empty

                ? guid.ToString("N")

                : "";
    }

    // =====================================================
    // PATIENT - GET MY MESSAGES
    // =====================================================

    [HttpGet("me/messages")]
    [Authorize(Roles = "Patient")]
    public Task<IActionResult> GetMyMessages(
        [FromQuery] int? beforeId = null,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        return ExecuteAsync(
            ChatSenderRole.Patient,

            actor => service.GetMessagesAsync(
                actor,
                null,
                beforeId,
                pageSize,
                ct));
    }

    // =====================================================
    // PATIENT - SEND MESSAGE
    // =====================================================

    [HttpPost("me/messages")]
    [Authorize(
        Roles = "Patient",
        Policy = "Permission:chat.send")]
    public Task<IActionResult> SendMyMessage(
        [FromBody] SendChatMessageDto dto,
        CancellationToken ct = default)
    {
        return MutateAsync(
            ChatSenderRole.Patient,

            actor => service.SendAsync(
                actor,
                null,
                dto,
                ct));
    }

    // =====================================================
    // PATIENT - MARK MESSAGES READ
    // =====================================================

    [HttpPatch("me/read")]
    [Authorize(Roles = "Patient")]
    public Task<IActionResult> MarkMyMessagesRead(
        [FromBody] MarkChatMessagesReadDto dto,
        CancellationToken ct = default)
    {
        return MutateAsync(
            ChatSenderRole.Patient,

            actor => service.MarkAsReadAsync(
                actor,
                null,
                dto,
                ct));
    }

    // =====================================================
    // PATIENT - UNREAD COUNT
    // =====================================================

    [HttpGet("me/unread-count")]
    [Authorize(Roles = "Patient")]
    public Task<IActionResult> GetMyUnreadCount(
        CancellationToken ct = default)
    {
        return ExecuteAsync(
            ChatSenderRole.Patient,

            actor => service.GetUnreadCountAsync(
                actor,
                ct));
    }

    // =====================================================
    // RECEPTIONIST - SHARED INBOX
    // =====================================================

    [HttpGet("inbox")]
    [Authorize(Roles = "Receptionist")]
    public Task<IActionResult> GetInbox(
        [FromQuery] string? search = null,
        [FromQuery] string? filter = "all",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 30,
        CancellationToken ct = default)
    {
        return ExecuteAsync(
            ChatSenderRole.Receptionist,

            actor => service.GetInboxAsync(
                actor,
                search,
                filter,
                page,
                pageSize,
                ct));
    }

    // =====================================================
    // RECEPTIONIST - PATIENT CHAT HISTORY
    // =====================================================

    [HttpGet("patients/{patientId:int}/messages")]
    [Authorize(Roles = "Receptionist")]
    public Task<IActionResult> GetPatientMessages(
        int patientId,
        [FromQuery] int? beforeId = null,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        return ExecuteAsync(
            ChatSenderRole.Receptionist,

            actor => service.GetMessagesAsync(
                actor,
                patientId,
                beforeId,
                pageSize,
                ct));
    }

    // =====================================================
    // RECEPTIONIST - SEND MESSAGE
    // =====================================================

    [HttpPost("patients/{patientId:int}/messages")]
    [Authorize(
        Roles = "Receptionist",
        Policy = "Permission:chat.send")]
    public Task<IActionResult> SendPatientMessage(
        int patientId,
        [FromBody] SendChatMessageDto dto,
        CancellationToken ct = default)
    {
        return MutateAsync(
            ChatSenderRole.Receptionist,

            actor => service.SendAsync(
                actor,
                patientId,
                dto,
                ct));
    }

    // =====================================================
    // RECEPTIONIST - MARK MESSAGES READ
    // =====================================================

    [HttpPatch("patients/{patientId:int}/read")]
    [Authorize(Roles = "Receptionist")]
    public Task<IActionResult> MarkPatientMessagesRead(
        int patientId,
        [FromBody] MarkChatMessagesReadDto dto,
        CancellationToken ct = default)
    {
        return MutateAsync(
            ChatSenderRole.Receptionist,

            actor => service.MarkAsReadAsync(
                actor,
                patientId,
                dto,
                ct));
    }

    // =====================================================
    // RECEPTIONIST - UNREAD COUNT
    // =====================================================

    [HttpGet("inbox/unread-count")]
    [Authorize(Roles = "Receptionist")]
    public Task<IActionResult> GetInboxUnreadCount(
        CancellationToken ct = default)
    {
        return ExecuteAsync(
            ChatSenderRole.Receptionist,

            actor => service.GetUnreadCountAsync(
                actor,
                ct));
    }
}