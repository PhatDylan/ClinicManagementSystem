using Hospital.Application.Common;
using Hospital.Domain.Common;

namespace Hospital.Application.Chat;

public interface IChatService
{
    // ==================== HISTORY ====================

    Task<ApiResponse<ChatHistoryDto>> GetMessagesAsync(
        ChatActor actor,
        int? patientId,
        int? beforeId,
        int pageSize,
        CancellationToken ct = default);

    // ==================== SEND ====================

    Task<ApiResponse<ChatMutationDto>> SendAsync(
        ChatActor actor,
        int? patientId,
        SendChatMessageDto dto,
        CancellationToken ct = default);

    // ==================== MARK AS READ ====================

    Task<ApiResponse<ChatMutationDto>> MarkAsReadAsync(
        ChatActor actor,
        int? patientId,
        MarkChatMessagesReadDto dto,
        CancellationToken ct = default);

    // ==================== SHARED INBOX ====================

    Task<ApiResponse<ChatInboxDto>> GetInboxAsync(
        ChatActor actor,
        string? search,
        string? filter,
        int page,
        int pageSize,
        CancellationToken ct = default);

    // ==================== UNREAD COUNT ====================

    Task<ApiResponse<ChatUnreadCountDto>> GetUnreadCountAsync(
        ChatActor actor,
        CancellationToken ct = default);
}