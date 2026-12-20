using Hospital.Api.Hubs;
using Hospital.Application.Interfaces;
using Hospital.Domain.Interfaces;

using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Hospital.Api.BackgroundServices;

public sealed class FollowUpBackgroundService(
    IServiceScopeFactory scopeFactory,
    IHubContext<ClinicRealtimeHub> hub,
    IConfiguration configuration,
    ILogger<FollowUpBackgroundService> logger)
    : BackgroundService
{
    // ==================== SETTINGS ====================

    private static readonly TimeSpan CheckInterval =
        TimeSpan.FromSeconds(60);

    private const int MaxEmailsPerBatch = 10;

    // =====================================================
    // BACKGROUND SERVICE ENTRY POINT
    // =====================================================

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "FollowUpBackgroundService started.");

        try
        {
            // Hai vòng lặp độc lập trong cùng Worker.
            //
            // SMTP chậm không làm gián đoạn việc
            // tạo thông báo Portal và xử lý lịch quá hạn.

            await Task.WhenAll(

                RunLoopAsync(
                    ProcessFollowUpsAsync,
                    "Portal reminder",
                    stoppingToken),

                RunLoopAsync(
                    ProcessEmailsAsync,
                    "Email reminder",
                    stoppingToken));
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Backend đang shutdown.
        }
        finally
        {
            logger.LogInformation(
                "FollowUpBackgroundService stopped.");
        }
    }

    // =====================================================
    // PERIODIC LOOP
    // =====================================================

    private async Task RunLoopAsync(
        Func<CancellationToken, Task> action,
        string jobName,
        CancellationToken ct)
    {
        using var timer =
            new PeriodicTimer(CheckInterval);

        // Kiểm tra ngay khi khởi động Backend.

        await RunSafelyAsync(
            action,
            jobName,
            ct);

        while (await timer.WaitForNextTickAsync(ct))
        {
            await RunSafelyAsync(
                action,
                jobName,
                ct);
        }
    }

    private async Task RunSafelyAsync(
        Func<CancellationToken, Task> action,
        string jobName,
        CancellationToken ct)
    {
        try
        {
            await action(ct);
        }
        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(
                "Follow-up job {JobName} failed. " +
                "Error type: {ErrorType}.",

                jobName,

                ex.GetType().Name);
        }
    }

    // =====================================================
    // PORTAL REMINDERS & EXPIRED APPOINTMENTS
    // =====================================================

    private async Task ProcessFollowUpsAsync(
        CancellationToken ct)
    {
        FollowUpMaintenanceResult result;

        await using (var scope =
            scopeFactory.CreateAsyncScope())
        {
            var repo = scope.ServiceProvider

                .GetRequiredService<
                    IFollowUpNotificationRepository>();

            result = await repo.ProcessDueAsync(
                DateTime.UtcNow,
                ct);
        }

        if (!result.HasChanges)
            return;

        logger.LogInformation(

            "Follow-up maintenance completed. " +

            "Expired: {ExpiredCount}, " +

            "Reminders: {ReminderCount}.",

            result.ExpiredCount,

            result.ReminderCount);

        // ==================== SIGNALR GROUPS ====================

        var groups = new HashSet<string>(
            StringComparer.Ordinal);

        foreach (var userId in result.PatientUserIds)
        {
            if (userId > 0)
            {
                groups.Add(
                    ClinicRealtimeHub.UserGroup(userId));
            }
        }

        foreach (var userId in result.DoctorUserIds)
        {
            if (userId > 0)
            {
                groups.Add(
                    ClinicRealtimeHub.UserGroup(userId));
            }
        }

        if (result.ExpiredCount > 0)
        {
            groups.Add(
                ClinicRealtimeHub.ReceptionistsGroup);

            groups.Add(
                ClinicRealtimeHub.AdminsGroup);
        }

        if (groups.Count == 0)
            return;

        // ==================== SEND REALTIME ====================

        try
        {
            // SessionKey rỗng: Event do hệ thống tạo.

            await hub.Clients

                .Groups(groups.ToArray())

                .SendAsync(
                    "AppointmentsChanged",
                    "",
                    ct);

            logger.LogInformation(

                "Follow-up realtime sent. " +

                "Groups: {GroupCount}.",

                groups.Count);
        }
        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                "Không gửi được thông báo realtime. " +
                "Error type: {ErrorType}.",

                ex.GetType().Name);
        }
    }

    // =====================================================
    // EMAIL REMINDERS
    // =====================================================

    private async Task ProcessEmailsAsync(
        CancellationToken ct)
    {
        for (var i = 0; i < MaxEmailsPerBatch; i++)
        {
            ct.ThrowIfCancellationRequested();

            FollowUpReminderEmail? reminder;

            // ==================== CLAIM EMAIL ====================

            await using (var scope =
                scopeFactory.CreateAsyncScope())
            {
                var repo = scope.ServiceProvider

                    .GetRequiredService<
                        IFollowUpNotificationRepository>();

                reminder = await repo.ClaimNextEmailAsync(
                    DateTime.UtcNow,
                    ct);
            }

            if (reminder is null)
                break;

            // ==================== SEND EMAIL ====================

            try
            {
                await using var scope =
                    scopeFactory.CreateAsyncScope();

                var emailService = scope.ServiceProvider

                    .GetRequiredService<IEmailService>();

                var appointmentUrl =
                    BuildAppointmentUrl(
                        reminder.AppointmentId);

                await emailService
                    .SendFollowUpReminderAsync(
                        reminder,
                        appointmentUrl,
                        ct);

                logger.LogInformation(

                    "Follow-up email accepted by SMTP. " +

                    "Attempt: {AttemptNumber}.",

                    reminder.AttemptNumber);
            }
            catch (OperationCanceledException)
                when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Không Log địa chỉ Email, nội dung bệnh án
                // hoặc thông tin xác thực SMTP.

                logger.LogWarning(

                    "Follow-up email attempt {AttemptNumber} failed. " +

                    "Error type: {ErrorType}.",

                    reminder.AttemptNumber,

                    ex.GetType().Name);

                // Repository đã ghi nhận thời gian thử gửi.
                // Đến lần kiểm tra tiếp theo, nếu đủ điều kiện
                // sẽ tự thử lại sau ít nhất 5 phút.

                continue;
            }

            // ==================== MARK EMAIL SUCCESS ====================

            try
            {
                await using var scope =
                    scopeFactory.CreateAsyncScope();

                var repo = scope.ServiceProvider

                    .GetRequiredService<
                        IFollowUpNotificationRepository>();

                // Cố gắng lưu kết quả ngay cả khi Worker
                // đang chuẩn bị shutdown.
                // SMTP đã chấp nhận Email tại thời điểm này.

                using var timeout =
                    new CancellationTokenSource(
                        TimeSpan.FromSeconds(10));

                var saved = await repo.CompleteEmailAsync(
                    reminder,
                    DateTime.UtcNow,
                    timeout.Token);

                if (!saved)
                {
                    logger.LogWarning(
                        "Email đã gửi nhưng đợt nhắc lịch " +
                        "không còn khớp với dữ liệu hiện tại.");
                }
            }
            catch (Exception ex)
            {
                logger.LogError(
                    "Email đã được SMTP chấp nhận nhưng " +
                    "chưa lưu được trạng thái thành công. " +
                    "Error type: {ErrorType}.",

                    ex.GetType().Name);
            }
        }
    }

    // =====================================================
    // PATIENT PORTAL LINK
    // =====================================================

    private string? BuildAppointmentUrl(
        int appointmentId)
    {
        var baseUrl =
            configuration["PatientPortal:BaseUrl"];

        if (string.IsNullOrWhiteSpace(baseUrl) ||

            !Uri.TryCreate(
                baseUrl.TrimEnd('/') + "/",
                UriKind.Absolute,
                out var baseUri))
        {
            return null;
        }

        if (baseUri.Scheme != Uri.UriSchemeHttps &&

            !(baseUri.Scheme == Uri.UriSchemeHttp &&
              baseUri.IsLoopback))
        {
            return null;
        }

        if (!string.IsNullOrEmpty(baseUri.UserInfo) ||

            !string.IsNullOrEmpty(baseUri.Query) ||

            !string.IsNullOrEmpty(baseUri.Fragment))
        {
            return null;
        }

        return new Uri(
            baseUri,

            $"patient/appointments?" +

            $"appointmentId={appointmentId}&tab=follow-up")

            .AbsoluteUri;
    }
}