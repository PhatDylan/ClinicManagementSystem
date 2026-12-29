using Microsoft.AspNetCore.SignalR.Client;

namespace Hospital.BlazorServer.Services;

public sealed class ClinicRealtimeClient : IAsyncDisposable
{
    private readonly IConfiguration _configuration;
    private readonly ClinicSessionContext _session;
    private readonly ILogger<ClinicRealtimeClient> _logger;

    private readonly SemaphoreSlim _connectionLock = new(1, 1);

    private HubConnection? _connection;
    private volatile bool _disposed;

    // ==================== CONNECTION STATE ====================

    public string SessionKey => _session.SessionKey;

    public bool IsConnected =>
        _connection?.State == HubConnectionState.Connected;

    public bool IsReconnecting =>
        _connection?.State == HubConnectionState.Reconnecting;

    // ==================== REALTIME EVENTS ====================

    public event Func<Task>? UsersChanged;

    public event Func<Task>? PatientsChanged;

    public event Func<Task>? AppointmentsChanged;

    public event Func<Task>? LabRequestsChanged;

    public event Func<Task>? LabResultsChanged;

    public event Func<Task>? PrescriptionsChanged;

    public event Func<Task>? MedicationsChanged;

    public event Func<Task>? StockChanged;

    public event Func<Task>? PaymentsChanged;

    public event Func<Task>? InvoicesChanged;

    public event Func<Task>? ServicesChanged;

    // ==================== LIVE CHAT ====================

    public event Func<Task>? ChatChanged;

    public event Func<string, Task>? DataChanged;

    public event Func<Task>? ConnectionStateChanged;
    public event Func<Task>? DoctorsChanged;


    // ==================== CONSTRUCTOR ====================

    public ClinicRealtimeClient(
        IConfiguration configuration,
        ClinicSessionContext session,
        ILogger<ClinicRealtimeClient> logger)
    {
        _configuration = configuration;
        _session = session;
        _logger = logger;
    }

    // ==================== CONNECT ====================

    public async Task ConnectAsync(
        string token,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException(
                "Thiếu JWT để kết nối SignalR.");
        }

        await _connectionLock.WaitAsync(ct);

        try
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(
                    nameof(ClinicRealtimeClient));
            }

            _connection ??= CreateConnection(token);

            if (_connection.State is
                HubConnectionState.Connected or
                HubConnectionState.Reconnecting or
                HubConnectionState.Connecting)
            {
                return;
            }

            await _connection.StartAsync(ct);

            _logger.LogInformation(
                "Clinic SignalR CONNECTED.");
        }
        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Không thể kết nối Clinic SignalR Hub.");

            throw;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    // ==================== CREATE CONNECTION ====================

    private HubConnection CreateConnection(string token)
    {
        var baseUrl = _configuration["ApiBaseUrl"]
            ?? throw new InvalidOperationException(
                "Thiếu cấu hình ApiBaseUrl.");

        var baseUri = new Uri(
            baseUrl.TrimEnd('/') + "/");

        var hubUri = new Uri(
            baseUri,
            $"hubs/clinic?sessionKey={SessionKey}");

        var connection = new HubConnectionBuilder()

            .WithUrl(hubUri, options =>
            {
                options.AccessTokenProvider =
                    () => Task.FromResult<string?>(token);
            })

            .WithAutomaticReconnect(
            [
                TimeSpan.Zero,
                TimeSpan.FromSeconds(2),
                TimeSpan.FromSeconds(5),
                TimeSpan.FromSeconds(10),
                TimeSpan.FromSeconds(30)
            ])

            .Build();

        // ==================== EXISTING EVENTS ====================

        Register(connection,
            "UsersChanged", () => UsersChanged);

        Register(connection,
            "PatientsChanged", () => PatientsChanged);

        Register(connection,
            "AppointmentsChanged", () => AppointmentsChanged);

        Register(connection,
            "LabRequestsChanged", () => LabRequestsChanged);

        Register(connection,
            "LabResultsChanged", () => LabResultsChanged);

        Register(connection,
            "PrescriptionsChanged", () => PrescriptionsChanged);

        Register(connection,
            "MedicationsChanged", () => MedicationsChanged);

        Register(connection,
            "StockChanged", () => StockChanged);

        Register(connection,
            "PaymentsChanged", () => PaymentsChanged);

        Register(connection,
            "InvoicesChanged", () => InvoicesChanged);

        Register(connection,
            "ServicesChanged", () => ServicesChanged);

        // ==================== LIVE CHAT EVENT ====================

        Register(connection,
            "ChatChanged", () => ChatChanged);

        Register(connection,
            "DoctorsChanged", () => DoctorsChanged);


        // ==================== RECONNECTING ====================

        connection.Reconnecting += async error =>
        {
            if (_disposed)
                return;

            _logger.LogWarning(
                error,
                "Clinic SignalR RECONNECTING.");

            await NotifyAsync(ConnectionStateChanged);
        };

        // ==================== RECONNECTED ====================

        connection.Reconnected += async _ =>
        {
            if (_disposed)
                return;

            _logger.LogInformation(
                "Clinic SignalR RECONNECTED.");

            await NotifyAsync(ConnectionStateChanged);

            await RefreshSubscribedDataAsync();
        };

        // ==================== CLOSED ====================

        connection.Closed += async error =>
        {
            if (_disposed)
                return;

            _logger.LogWarning(
                error,
                "Clinic SignalR CLOSED.");

            await NotifyAsync(ConnectionStateChanged);
        };

        return connection;
    }

    // ==================== REGISTER EVENT ====================

    private void Register(
        HubConnection connection,
        string eventName,
        Func<Func<Task>?> getHandlers)
    {
        connection.On<string>(
            eventName,

            sourceSessionKey =>
                HandleEventAsync(
                    eventName,
                    sourceSessionKey,
                    getHandlers()));
    }

    // ==================== RECEIVE EVENT ====================

    private async Task HandleEventAsync(
        string eventName,
        string? sourceSessionKey,
        Func<Task>? handlers)
    {
        if (_disposed)
            return;

        var isOwnSession =
            !string.IsNullOrWhiteSpace(sourceSessionKey) &&

            string.Equals(
                sourceSessionKey,
                SessionKey,
                StringComparison.OrdinalIgnoreCase);

        // Các nghiệp vụ cũ giữ nguyên cơ chế SessionKey.
        //
        // ChatChanged không bỏ qua phiên hiện tại,
        // vì Chatbox, Shared Inbox và Badge là
        // các component độc lập cần đồng bộ với nhau.

        if (isOwnSession && eventName is not ("ChatChanged" or "UsersChanged" or "DoctorsChanged"))
        {
            _logger.LogDebug(
                "Realtime SKIP own session: {EventName}",
                eventName);

            return;
        }


        _logger.LogInformation(
            "Realtime RECEIVE: {EventName}",
            eventName);

        await NotifyDataChangedAsync(eventName);

        await NotifyAsync(handlers);
    }

    // ==================== EXECUTE HANDLERS ====================

    private async Task NotifyAsync(
        Func<Task>? handlers)
    {
        if (_disposed || handlers is null)
            return;

        foreach (var handler in handlers
            .GetInvocationList()
            .Cast<Func<Task>>())
        {
            if (_disposed)
                return;

            try
            {
                await handler();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Lỗi xử lý sự kiện Clinic SignalR.");
            }
        }
    }

    private async Task NotifyDataChangedAsync(
        string eventName)
    {
        var handlers = DataChanged;

        if (_disposed || handlers is null)
            return;

        foreach (var handler in handlers
            .GetInvocationList()
            .Cast<Func<string, Task>>())
        {
            if (_disposed)
                return;

            try
            {
                await handler(eventName);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Lỗi xử lý realtime {EventName}.",
                    eventName);
            }
        }
    }

    // ==================== REFRESH AFTER RECONNECT ====================

    private async Task RefreshSubscribedDataAsync()
    {
        await NotifyDataChangedAsync("*");

        var allHandlers = new Func<Task>?[]
        {
            UsersChanged,
            PatientsChanged,
            AppointmentsChanged,
            LabRequestsChanged,
            LabResultsChanged,
            PrescriptionsChanged,
            MedicationsChanged,
            StockChanged,
            PaymentsChanged,
            InvoicesChanged,
            ServicesChanged,
            ChatChanged,
            DoctorsChanged
        };

        var uniqueHandlers = allHandlers

            .Where(x => x is not null)

            .SelectMany(x => x!.GetInvocationList())

            .Cast<Func<Task>>()

            .Distinct()

            .ToArray();

        foreach (var handler in uniqueHandlers)
        {
            await NotifyAsync(handler);
        }
    }

    // ==================== DISPOSE ====================

    public async ValueTask DisposeAsync()
    {
        await _connectionLock.WaitAsync();

        HubConnection? connection;

        try
        {
            if (_disposed)
                return;

            _disposed = true;

            connection = _connection;

            _connection = null;
        }
        finally
        {
            _connectionLock.Release();
        }

        if (connection is not null)
        {
            await connection.DisposeAsync();
        }
    }
}