    using System.Threading.Channels;

    using Hospital.Application.Interfaces;
    using Hospital.Domain.Interfaces;

    namespace Hospital.Api.BackgroundServices;

    // =====================================================
    // EMAIL QUEUE
    // =====================================================

    public sealed class AccountOtpEmailQueue : IAccountOtpEmailQueue
    {
        private readonly Channel<AccountOtpEmailJob> _channel =

            Channel.CreateBounded<AccountOtpEmailJob>(
                new BoundedChannelOptions(100)
                {
                    SingleReader = true,

                    SingleWriter = false,

                    FullMode = BoundedChannelFullMode.Wait,

                    AllowSynchronousContinuations = false
                });

        public bool TryEnqueue(AccountOtpEmailJob job)
        {
            return _channel.Writer.TryWrite(job);
        }

        public IAsyncEnumerable<AccountOtpEmailJob> ReadAllAsync(
            CancellationToken ct = default)
        {
            return _channel.Reader.ReadAllAsync(ct);
        }
    }

    // =====================================================
    // EMAIL BACKGROUND WORKER
    // =====================================================

    public sealed class AccountOtpEmailWorker(
        AccountOtpEmailQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<AccountOtpEmailWorker> logger)
        : BackgroundService
    {
        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            try
            {
                await foreach (var job in
                    queue.ReadAllAsync(stoppingToken))
                {
                    try
                    {
                        var now = DateTime.UtcNow;

                        // Không gửi OTP đã hết hạn.

                        if (job.ExpiresAtUtc <= now)
                            continue;

                        await using var scope =
                            scopeFactory.CreateAsyncScope();

                        var repo = scope.ServiceProvider

                            .GetRequiredService<
                                IAccountRecoveryRepository>();

                        var emailService = scope.ServiceProvider

                            .GetRequiredService<IEmailService>();

                        // Kiểm tra OTP chưa bị thay thế
                        // bởi yêu cầu gửi lại hoặc đổi mật khẩu.

                        var isCurrent =
                            await repo.IsDispatchCurrentAsync(
                                job.ChallengeId,
                                now,
                                stoppingToken);

                        if (!isCurrent)
                            continue;

                        if (job.ExpiresAtUtc <= DateTime.UtcNow)
                            continue;

                        // Gửi Email bên ngoài transaction.

                        await emailService.SendOtpAsync(
                            job.RecipientEmail,
                            job.RecipientName,
                            job.OtpCode,
                            job.Purpose,
                            stoppingToken);
                    }
                    catch (OperationCanceledException)
                        when (stoppingToken.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (Exception ex)
                    {
                        // Không ghi OTP, Email, Password
                        // hoặc nội dung SMTP vào Log.

                        logger.LogWarning(
                            "Không gửi được OTP. Loại lỗi: {ErrorType}",
                            ex.GetType().Name);
                    }
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                // Application đang dừng.
            }
        }
    }