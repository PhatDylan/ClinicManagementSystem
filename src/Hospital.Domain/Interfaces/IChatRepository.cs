using Hospital.Domain.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Interfaces;

public interface IChatRepository
{
    // ==================== ACCESS ====================

    Task<bool> HasAccessAsync(
        ChatActor actor,
        string permission,
        CancellationToken ct = default);

    Task<ChatPatientInfo?> GetPatientByUserIdAsync(
        int userId,
        CancellationToken ct = default);

    Task<ChatPatientInfo?> GetPatientAsync(
        int patientId,
        CancellationToken ct = default);

    // ==================== CHAT HISTORY ====================

    Task<List<ChatMessage>> GetMessagesAsync(
        int patientId,
        int? beforeId,
        int take,
        CancellationToken ct = default);

    // ==================== SHARED INBOX ====================

    Task<List<ChatInboxReadModel>> GetInboxAsync(
        string? search,
        string filter,
        int skip,
        int take,
        CancellationToken ct = default);

    // ==================== UNREAD ====================

    Task<int> CountUnreadAsync(
        int? patientId,
        ChatSenderRole incomingRole,
        CancellationToken ct = default);

    Task<int> CountUnreadConversationsAsync(
        int? patientId,
        ChatSenderRole incomingRole,
        CancellationToken ct = default);

    Task<int> CountUnansweredConversationsAsync(
        CancellationToken ct = default);

    // ==================== SEND ====================

    Task AddAsync(
        ChatMessage message,
        CancellationToken ct = default);

    Task SaveChangesAsync(
        CancellationToken ct = default);

    // ==================== MARK AS READ ====================

    Task<int> MarkAsReadAsync(
        int patientId,
        ChatSenderRole incomingRole,
        IReadOnlyCollection<int> messageIds,
        int readerUserId,
        DateTime readAtUtc,
        CancellationToken ct = default);
}