using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Hospital.Domain.Enums;

namespace Hospital.Application.Chat;

// =====================================================
// SEND MESSAGE
// =====================================================

public sealed class SendChatMessageDto
{
    [Required(ErrorMessage = "Vui lòng nhập tin nhắn.")]
    [StringLength(
        2000,
        ErrorMessage = "Tin nhắn tối đa 2000 ký tự.")]
    public string Content { get; set; } = "";
}

// =====================================================
// MARK AS READ
// =====================================================

public sealed class MarkChatMessagesReadDto
{
    public List<int> MessageIds { get; set; } = [];
}

// =====================================================
// MESSAGE RESPONSE
// =====================================================

public sealed class ChatMessageDto
{
    public int Id { get; set; }

    public int PatientId { get; set; }

    public ChatSenderRole SenderRole { get; set; }

    public string SenderName { get; set; } = "";

    public int? SenderUserId { get; set; }

    public string Content { get; set; } = "";

    public DateTime SentAtUtc { get; set; }

    public bool IsMine { get; set; }

    public bool IsRead { get; set; }

    public DateTime? ReadAtUtc { get; set; }
}

// =====================================================
// CHAT HISTORY
// =====================================================

public sealed class ChatHistoryDto
{
    public int PatientId { get; set; }

    public string PatientName { get; set; } = "";

    public bool CanSendMessages { get; set; }

    public List<ChatMessageDto> Messages { get; set; } = [];

    public bool HasMore { get; set; }

    public int? NextBeforeId { get; set; }

    public int UnreadCount { get; set; }
}

// =====================================================
// RECEPTIONIST SHARED INBOX ITEM
// =====================================================

public sealed class ChatInboxItemDto
{
    public int PatientId { get; set; }

    public string PatientName { get; set; } = "";

    public string? PatientPhone { get; set; }

    public int LastMessageId { get; set; }

    public string LastMessage { get; set; } = "";

    public ChatSenderRole LastSenderRole { get; set; }

    public DateTime LastMessageAtUtc { get; set; }

    public int UnreadCount { get; set; }

    public bool NeedsReply { get; set; }

    public bool CanSendMessages { get; set; }
}

// =====================================================
// SHARED INBOX RESPONSE
// =====================================================

public sealed class ChatInboxDto
{
    public List<ChatInboxItemDto> Items { get; set; } = [];

    public int Page { get; set; }

    public int PageSize { get; set; }

    public bool HasMore { get; set; }

    public int UnreadCount { get; set; }

    public int UnreadConversationCount { get; set; }

    public int UnansweredConversationCount { get; set; }
}

// =====================================================
// UNREAD BADGE
// =====================================================

public sealed class ChatUnreadCountDto
{
    public int Count { get; set; }

    public int ConversationCount { get; set; }

    public int UnansweredConversationCount { get; set; }
}

// =====================================================
// SEND / MARK READ RESPONSE
// =====================================================

public sealed class ChatMutationDto
{
    public int PatientId { get; set; }

    // Chỉ dùng nội bộ để gửi SignalR
    // đến đúng tài khoản Patient.

    [JsonIgnore]
    public int? PatientUserId { get; set; }

    public ChatMessageDto? Message { get; set; }

    public int MarkedCount { get; set; }
}