using Hospital.Api.Hubs;
using Hospital.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Hospital.Api.BackgroundServices;

public sealed class ClinicSessionValidationWorker(ClinicSessionRegistry registry, IServiceScopeFactory scopeFactory, ILogger<ClinicSessionValidationWorker> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval =
        TimeSpan.FromSeconds(5);

    // ==================== BACKGROUND EXECUTION ====================

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            CheckInterval);

        try
        {
            while (await timer.WaitForNextTickAsync(
                stoppingToken))
            {
                await ValidateSessionsAsync(
                    stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Application đang dừng.
        }
    }

    // ==================== VALIDATE SESSIONS ====================

    private async Task ValidateSessionsAsync(
        CancellationToken ct)
    {
        var sessions = registry.Snapshot();

        if (sessions.Length == 0)
            return;

        try
        {
            await using var scope =
                scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<HospitalDbContext>();

            // Chỉ kiểm tra các tài khoản
            // đang có kết nối SignalR.

            var userIds = sessions

                .Select(s => s.UserId)

                .Distinct()

                .ToArray();

            // Chia truy vấn thành từng nhóm.

            foreach (var ids in userIds.Chunk(500))
            {
                var users = await db.Users

                    .AsNoTracking()

                    .Where(u => ids.Contains(u.Id))

                    .Select(u => new
                    {
                        u.Id,
                        u.IsActive,
                        u.TokenVersion
                    })

                    .ToDictionaryAsync(u => u.Id, ct);

                var idSet = ids.ToHashSet();

                foreach (var session in sessions)
                {
                    if (!idSet.Contains(session.UserId))
                        continue;

                    var isValid =

                        users.TryGetValue(
                            session.UserId,
                            out var user)

                        && user.IsActive

                        && user.TokenVersion ==
                            session.TokenVersion;

                    if (!isValid)
                    {
                        AbortSafely(
                            session.ConnectionId);
                    }
                }
            }
        }
        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                "Không kiểm tra được phiên SignalR. " +
                "Loại lỗi: {ErrorType}",
                ex.GetType().Name);

            // Fail closed:
            // Nếu không xác minh được trạng thái tài khoản,
            // ngắt các kết nối trong lần kiểm tra này.

            foreach (var session in sessions)
            {
                AbortSafely(
                    session.ConnectionId);
            }
        }
    }

    // ==================== SAFE ABORT ====================

    private void AbortSafely(string connectionId)
    {
        try
        {
            registry.Abort(connectionId);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                "Lỗi khi ngắt kết nối SignalR: {ErrorType}",
                ex.GetType().Name);
        }
    }
}