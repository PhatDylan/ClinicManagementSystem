using Hospital.Domain.Enums;

namespace Hospital.Domain.Common;

// ==================== AUTHENTICATED ACTOR ====================

public sealed record ChatActor(
    int UserId,
    int TokenVersion,
    ChatSenderRole Role
);

// ==================== PATIENT INFORMATION ====================

public sealed class ChatPatientInfo
{
    public int Id { get; set; }

    public int? UserId { get; set; }

    public string FullName { get; set; } = "";

    public string? Phone { get; set; }

    public bool CanReceiveMessages { get; set; }
}

// ==================== SHARED INBOX ====================

public sealed class ChatInboxReadModel
{
    public int PatientId { get; set; }

    public string PatientName { get; set; } = "";

    public string? PatientPhone { get; set; }

    public int LastMessageId { get; set; }

    public string LastMessage { get; set; } = "";

    public ChatSenderRole LastSenderRole { get; set; }

    public DateTime LastMessageAtUtc { get; set; }

    public int UnreadCount { get; set; }

    public bool CanReceiveMessages { get; set; }
}