using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Hospital.Api.Hubs;
using Hospital.Application.Common;
using Hospital.Domain.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/follow-up-reminders")]
[Authorize(Roles = "Patient")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class FollowUpRemindersController(
    IFollowUpNotificationRepository repo,
    IHubContext<ClinicRealtimeHub> hub,
    ILogger<FollowUpRemindersController> logger)
    : ControllerBase
{
    // ==================== MARK REMINDER READ ====================

    [HttpPatch("{appointmentId:int}/read")]
    public async Task<IActionResult> MarkRead(
        int appointmentId,
        [FromBody] MarkReminderReadDto dto,
        CancellationToken ct)
    {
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
            return Unauthorized(
                ApiResponse<bool>.Fail(
                    "Phiên đăng nhập không hợp lệ.",
                    401));
        }

        if (appointmentId <= 0 ||

            dto.ReminderAtUtc ==
                DateTimeOffset.MinValue)
        {
            return BadRequest(
                ApiResponse<bool>.Fail(
                    "Thông tin nhắc lịch không hợp lệ.",
                    400));
        }

        var updated = await repo.MarkReminderReadAsync(
            userId,

            appointmentId,

            dto.ReminderAtUtc.UtcDateTime,

            DateTime.UtcNow,

            ct);

        if (!updated)
        {
            return NotFound(
                ApiResponse<bool>.Fail(
                    "Thông báo không tồn tại hoặc " +
                    "không còn hiệu lực.",
                    404));
        }

        // Đồng bộ các tab hoặc thiết bị khác
        // của chính tài khoản Patient.

        try
        {
            using var timeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(3));

            await hub.Clients

                .Group(
                    ClinicRealtimeHub.UserGroup(userId))

                .SendAsync(
                    "AppointmentsChanged",
                    "",
                    timeout.Token);
        }
        catch
        {
            logger.LogWarning(
                "Không gửi được sự kiện cập nhật " +
                "trạng thái đọc thông báo tái khám.");
        }

        return Ok(
            ApiResponse<bool>.Ok(
                true,
                "Đã đánh dấu thông báo đã đọc."));
    }

    public sealed class MarkReminderReadDto
    {
        public DateTimeOffset ReminderAtUtc { get; set; }
    }
}