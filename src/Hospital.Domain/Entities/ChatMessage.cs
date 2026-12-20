using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class ChatMessage : BaseEntity
{
    // ==================== CONVERSATION ====================

    public int PatientId { get; set; }

    public Patient Patient { get; set; } = null!;

    // ==================== SENDER ====================

    public int SenderUserId { get; set; }

    public User SenderUser { get; set; } = null!;

    public ChatSenderRole SenderRole { get; set; }

    // ==================== MESSAGE ====================

    public string Content { get; set; } = string.Empty;

    public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;

    // ==================== READ STATUS ====================

    public bool IsRead { get; set; }

    public DateTime? ReadAtUtc { get; set; }

    public int? ReadByUserId { get; set; }

    public User? ReadByUser { get; set; }
}