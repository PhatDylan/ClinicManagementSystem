using System.Globalization;

namespace Hospital.BlazorServer.Models;

public sealed class ChatMessageRow
{
    public int Id { get; set; }

    public int PatientId { get; set; }

    public string SenderRole { get; set; } = "";

    public string SenderName { get; set; } = "";

    public int? SenderUserId { get; set; }

    public string Content { get; set; } = "";

    public DateTimeOffset SentAtUtc { get; set; }

    public bool IsMine { get; set; }

    public bool IsRead { get; set; }

    public DateTimeOffset? ReadAtUtc { get; set; }
}

public sealed class ChatHistoryRow
{
    public int PatientId { get; set; }

    public string PatientName { get; set; } = "";

    public bool CanSendMessages { get; set; }

    public List<ChatMessageRow> Messages { get; set; } = [];

    public bool HasMore { get; set; }

    public int? NextBeforeId { get; set; }

    public int UnreadCount { get; set; }
}

public sealed class ChatInboxItemRow
{
    public int PatientId { get; set; }

    public string PatientName { get; set; } = "";

    public string? PatientPhone { get; set; }

    public int LastMessageId { get; set; }

    public string LastMessage { get; set; } = "";

    public string LastSenderRole { get; set; } = "";

    public DateTimeOffset LastMessageAtUtc { get; set; }

    public int UnreadCount { get; set; }

    public bool NeedsReply { get; set; }

    public bool CanSendMessages { get; set; }
}

public sealed class ChatInboxRow
{
    public List<ChatInboxItemRow> Items { get; set; } = [];

    public int Page { get; set; }

    public int PageSize { get; set; }

    public bool HasMore { get; set; }

    public int UnreadCount { get; set; }

    public int UnreadConversationCount { get; set; }

    public int UnansweredConversationCount { get; set; }
}

public sealed class ChatUnreadCountRow
{
    public int Count { get; set; }

    public int ConversationCount { get; set; }

    public int UnansweredConversationCount { get; set; }
}

public sealed class ChatMutationRow
{
    public int PatientId { get; set; }

    public ChatMessageRow? Message { get; set; }

    public int MarkedCount { get; set; }
}

public sealed class ChatPresenceRow
{
    public bool IsOnline { get; set; }
}

// ==================== DISPLAY HELPERS ====================

public static class ClinicChatUi
{
    private static readonly TimeSpan VietnamOffset =
        TimeSpan.FromHours(7);

    private static DateTimeOffset Now =>
        DateTimeOffset.UtcNow.ToOffset(VietnamOffset);

    public static DateTime LocalDate(
        DateTimeOffset value)
    {
        return value.ToOffset(VietnamOffset).Date;
    }

    public static string Time(DateTimeOffset value)
    {
        return value.ToOffset(VietnamOffset)
            .ToString("HH:mm");
    }

    public static string DateLabel(
        DateTimeOffset value)
    {
        var local = value.ToOffset(VietnamOffset);

        if (local.Date == Now.Date)
            return $"Hôm nay, {local:dd/MM/yyyy}";

        if (local.Date == Now.Date.AddDays(-1))
            return "Hôm qua";

        return local.ToString(
            "dd/MM/yyyy",
            CultureInfo.GetCultureInfo("vi-VN"));
    }

    public static string InboxTime(
        DateTimeOffset value)
    {
        var local = value.ToOffset(VietnamOffset);

        if (local.Date == Now.Date)
            return local.ToString("HH:mm");

        if (local.Date == Now.Date.AddDays(-1))
            return "Hôm qua";

        return local.ToString("dd/MM");
    }

    public static string Initials(string? name)
    {
        var parts = (name ?? "")

            .Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries);

        return parts.Length == 0

            ? "BN"

            : string.Concat(parts
                .TakeLast(2)
                .Select(x =>
                    char.ToUpperInvariant(x[0])));
    }

    public static string Badge(int count)
    {
        return count > 99
            ? "99+"
            : count.ToString();
    }
}