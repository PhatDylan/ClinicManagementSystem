using System.Collections.Concurrent;

namespace Hospital.Api.Hubs;

public sealed class ClinicSessionRegistry
{
    private readonly ConcurrentDictionary<string, ClinicSession>
        _sessions = new();

    // ==================== REGISTER CONNECTION ====================

    public void Register(
        string connectionId,
        int userId,
        int tokenVersion,
        Action abortConnection)
    {
        _sessions[connectionId] = new ClinicSession(
            connectionId,
            userId,
            tokenVersion,
            abortConnection);
    }

    // ==================== REMOVE CONNECTION ====================

    public void Remove(string connectionId)
    {
        _sessions.TryRemove(
            connectionId,
            out _);
    }

    // ==================== GET ACTIVE CONNECTIONS ====================

    public ClinicSession[] Snapshot()
    {
        return _sessions.Values.ToArray();
    }

    // ==================== ABORT CONNECTION ====================

    public void Abort(string connectionId)
    {
        if (!_sessions.TryRemove(
                connectionId,
                out var session))
        {
            return;
        }

        session.AbortConnection();
    }
}

// ==================== SESSION MODEL ====================

public sealed record ClinicSession(
    string ConnectionId,
    int UserId,
    int TokenVersion,
    Action AbortConnection);