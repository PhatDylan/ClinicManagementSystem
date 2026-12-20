using System.Security.Claims;
using Hospital.Api.Hubs;
using Hospital.Api.Models.Notifications;
using Hospital.Application.Common;
using Hospital.Application.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Hospital.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Receptionist,Doctor,Technician,Pharmacist,Patient")]

public sealed class NotificationsController(
    INotificationService service,
    IHubContext<ClinicRealtimeHub> hub,
    ILogger<NotificationsController> logger) : ControllerBase
{
    private ObjectResult ToActionResult<T>(ApiResponse<T> response)
    {
        return StatusCode(response.StatusCode, response);
    }

    private int? CurrentUserId()
    {
        var value = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return int.TryParse(value, out var id)
            ? id
            : null;
    }

    // =====================================================
    // GET MY NOTIFICATIONS
    // =====================================================

    [HttpGet("me")]
    public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        var roles = User
            .FindAll(ClaimTypes.Role)
            .Select(x => x.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var response = await service.GetMineAsync(actor.Value, roles, ct);

        return ToActionResult(response);
    }

    [HttpPost("doctor-schedule-absence")]
    [Authorize(Roles = "Doctor")]
    [EndpointSummary("Notify Admin and receptionists about a doctor's unavailable shift")]
    [EndpointDescription("Creates persistent notifications for active Admin and Receptionist users without changing the recurring schedule.")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SubmitDoctorScheduleAbsence(
        [FromBody] SubmitDoctorScheduleAbsenceRequest request,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        var response =
            await service.SubmitDoctorScheduleAbsenceAsync(
                actor.Value,
                request.DoctorScheduleId,
                request.RequestedDate,
                request.Reason,
                ct);

        if (response.Success)
            await NotifyScheduleAbsenceRecipientsAsync();

        return ToActionResult(response);
    }

    [HttpPatch("doctor-schedules/{notificationId:int}/read")]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> MarkDoctorScheduleRead(
        int notificationId,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        var response =
            await service.MarkDoctorScheduleReadAsync(
                actor.Value,
                notificationId,
                ct);

        if (response.Success)
            await NotifyUserAsync(actor.Value);

        return ToActionResult(response);
    }

    [HttpPatch("doctor-schedules/read-all")]
    [Authorize(Roles = "Doctor")]
    public async Task<IActionResult> MarkAllDoctorSchedulesRead(
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        var response =
            await service.MarkAllDoctorSchedulesReadAsync(
                actor.Value,
                ct);

        if (response.Success &&
            response.Data is int count &&
            count > 0)
            await NotifyUserAsync(actor.Value);

        return ToActionResult(response);
    }

    [HttpPatch("{notificationId:int}/read")]
    public async Task<IActionResult> MarkNotificationRead(
        int notificationId,
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        var response =
            await service.MarkNotificationReadAsync(
                actor.Value,
                notificationId,
                ct);

        if (response.Success)
            await NotifyUserAsync(actor.Value);

        return ToActionResult(response);
    }

    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllNotificationsRead(
        CancellationToken ct)
    {
        var actor = CurrentUserId();

        if (actor is null)
            return Unauthorized();

        var response =
            await service.MarkAllNotificationsReadAsync(
                actor.Value,
                ct);

        if (response.Success &&
            response.Data is int count &&
            count > 0)
            await NotifyUserAsync(actor.Value);

        return ToActionResult(response);
    }

    private async Task NotifyUserAsync(int userId)
    {
        try
        {
            using var timeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(3));

            await hub.Clients
                .Group(ClinicRealtimeHub.UserGroup(userId))
                .SendAsync(
                    "AppointmentsChanged",
                    "",
                    timeout.Token);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Could not broadcast doctor schedule notification read state for user {UserId}.",
                userId);
        }
    }

    private async Task NotifyScheduleAbsenceRecipientsAsync()
    {
        try
        {
            using var timeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(3));

            await Task.WhenAll(
                hub.Clients
                    .Group(ClinicRealtimeHub.AdminsGroup)
                    .SendAsync(
                        "AppointmentsChanged",
                        "",
                        timeout.Token),
                hub.Clients
                    .Group(ClinicRealtimeHub.ReceptionistsGroup)
                    .SendAsync(
                        "AppointmentsChanged",
                        "",
                        timeout.Token));
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Could not broadcast doctor schedule absence notification.");
        }
    }

}