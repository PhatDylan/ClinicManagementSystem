using Hospital.Application.Common;
using Hospital.Domain.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;

namespace Hospital.Application.Chat;

public sealed class ChatService(IChatRepository repo) : IChatService
{
    // ==================== CONSTANTS ====================

    private const int MaxMessageLength = 2000;

    private const int MaxHistoryPageSize = 100;

    private const int MaxInboxPageSize = 50;

    private const int MaxReadMessageIds = 100;

    private const string ReadPermission = "chat.read";

    private const string SendPermission = "chat.send";

    // =====================================================
    // HELPERS
    // =====================================================

    private static DateTime Utc(DateTime value)
    {
        return DateTime.SpecifyKind(
            value,
            DateTimeKind.Utc);
    }

    private static DateTime? UtcNullable(DateTime? value)
    {
        return value.HasValue

            ? Utc(value.Value)

            : null;
    }

    private static ChatSenderRole IncomingRole(
        ChatActor actor)
    {
        return actor.Role == ChatSenderRole.Patient

            ? ChatSenderRole.Receptionist

            : ChatSenderRole.Patient;
    }

    // =====================================================
    // MAP MESSAGE
    // =====================================================

    private static ChatMessageDto MapMessage(
        ChatMessage message,
        ChatActor actor,
        string patientName)
    {
        return new ChatMessageDto
        {
            Id = message.Id,

            PatientId = message.PatientId,

            SenderRole = message.SenderRole,

            SenderName =
                message.SenderRole == ChatSenderRole.Patient

                    ? patientName

                    : "Quầy lễ tân",

            // Không công bố ID tài khoản nội bộ
            // của nhân viên cho bệnh nhân.

            SenderUserId =
                actor.Role == ChatSenderRole.Receptionist

                    ? message.SenderUserId

                    : null,

            Content = message.Content,

            SentAtUtc = Utc(message.SentAtUtc),

            // Với Shared Inbox, tất cả tin nhắn
            // của lễ tân nằm phía bên phải.

            IsMine = message.SenderRole == actor.Role,

            IsRead = message.IsRead,

            ReadAtUtc = UtcNullable(message.ReadAtUtc)
        };
    }

    // =====================================================
    // MAP INBOX
    // =====================================================

    private static ChatInboxItemDto MapInbox(
        ChatInboxReadModel item)
    {
        return new ChatInboxItemDto
        {
            PatientId = item.PatientId,

            PatientName = item.PatientName,

            PatientPhone = item.PatientPhone,

            LastMessageId = item.LastMessageId,

            LastMessage = item.LastMessage,

            LastSenderRole = item.LastSenderRole,

            LastMessageAtUtc =
                Utc(item.LastMessageAtUtc),

            UnreadCount = item.UnreadCount,

            // Đã đọc không có nghĩa là đã trả lời.

            NeedsReply =
                item.LastSenderRole == ChatSenderRole.Patient,

            CanSendMessages =
                item.CanReceiveMessages
        };
    }

    // =====================================================
    // AUTHORIZATION
    // =====================================================

    private async Task<bool> HasAccessAsync(
        ChatActor actor,
        string permission,
        CancellationToken ct)
    {
        if (actor.UserId <= 0 ||
            actor.TokenVersion < 0)
        {
            return false;
        }

        if (actor.Role is not
            (ChatSenderRole.Patient or
             ChatSenderRole.Receptionist))
        {
            return false;
        }

        return await repo.HasAccessAsync(
            actor,
            permission,
            ct);
    }

    // =====================================================
    // RESOLVE PATIENT / CONVERSATION
    // =====================================================

    private async Task<(
        ChatPatientInfo? Patient,
        int StatusCode,
        string Error)> ResolveConversationAsync(
            ChatActor actor,
            int? requestedPatientId,
            string permission,
            CancellationToken ct)
    {
        if (!await HasAccessAsync(
                actor,
                permission,
                ct))
        {
            return (
                null,
                403,
                "Bạn không có quyền sử dụng Chatbox.");
        }

        // ==================== PATIENT ====================

        if (actor.Role == ChatSenderRole.Patient)
        {
            // Patient chỉ được sử dụng cuộc trò chuyện
            // của chính mình.

            if (requestedPatientId.HasValue)
            {
                return (
                    null,
                    403,
                    "Bệnh nhân không được chọn cuộc trò chuyện của người khác.");
            }

            var patient =
                await repo.GetPatientByUserIdAsync(
                    actor.UserId,
                    ct);

            if (patient is null)
            {
                return (
                    null,
                    403,
                    "Tài khoản chưa được liên kết hồ sơ bệnh nhân.");
            }

            return (
                patient,
                200,
                "");
        }

        // ==================== RECEPTIONIST ====================

        if (requestedPatientId is not > 0)
        {
            return (
                null,
                400,
                "Vui lòng chọn bệnh nhân.");
        }

        var target = await repo.GetPatientAsync(
            requestedPatientId.Value,
            ct);

        if (target is null)
        {
            return (
                null,
                404,
                "Không tìm thấy bệnh nhân.");
        }

        return (
            target,
            200,
            "");
    }

    // =====================================================
    // GET MESSAGE HISTORY
    // =====================================================

    public async Task<ApiResponse<ChatHistoryDto>>
        GetMessagesAsync(
            ChatActor actor,
            int? patientId,
            int? beforeId,
            int pageSize,
            CancellationToken ct = default)
    {
        if (beforeId.HasValue &&
            beforeId.Value <= 0)
        {
            return ApiResponse<ChatHistoryDto>.Fail(
                "Mã tin nhắn phân trang không hợp lệ.",
                400);
        }

        if (pageSize < 1 ||
            pageSize > MaxHistoryPageSize)
        {
            return ApiResponse<ChatHistoryDto>.Fail(
                $"Số tin nhắn mỗi lần tải phải từ 1 đến " +
                $"{MaxHistoryPageSize}.",
                400);
        }

        var access =
            await ResolveConversationAsync(
                actor,
                patientId,
                ReadPermission,
                ct);

        if (access.Patient is null)
        {
            return ApiResponse<ChatHistoryDto>.Fail(
                access.Error,
                access.StatusCode);
        }

        var patient = access.Patient;

        // Lấy thêm 1 dòng để xác định HasMore.

        var rows = await repo.GetMessagesAsync(
            patient.Id,
            beforeId,
            pageSize + 1,
            ct);

        var hasMore = rows.Count > pageSize;

        var messages = rows

            .Take(pageSize)

            .OrderBy(x => x.Id)

            .Select(x => MapMessage(
                x,
                actor,
                patient.FullName))

            .ToList();

        var unreadCount = await repo.CountUnreadAsync(
            patient.Id,
            IncomingRole(actor),
            ct);

        var canSend =
            patient.CanReceiveMessages &&

            await HasAccessAsync(
                actor,
                SendPermission,
                ct);

        var result = new ChatHistoryDto
        {
            PatientId = patient.Id,

            PatientName = patient.FullName,

            Messages = messages,

            CanSendMessages = canSend,

            HasMore = hasMore,

            NextBeforeId =
                hasMore && messages.Count > 0

                    ? messages[0].Id

                    : null,

            UnreadCount = unreadCount
        };

        return ApiResponse<ChatHistoryDto>.Ok(
            result,
            "Lấy lịch sử tin nhắn thành công.");
    }

    // =====================================================
    // SEND MESSAGE
    // =====================================================

    public async Task<ApiResponse<ChatMutationDto>>
        SendAsync(
            ChatActor actor,
            int? patientId,
            SendChatMessageDto dto,
            CancellationToken ct = default)
    {
        var access =
            await ResolveConversationAsync(
                actor,
                patientId,
                SendPermission,
                ct);

        if (access.Patient is null)
        {
            return ApiResponse<ChatMutationDto>.Fail(
                access.Error,
                access.StatusCode);
        }

        var patient = access.Patient;

        if (!patient.CanReceiveMessages)
        {
            return ApiResponse<ChatMutationDto>.Fail(
                "Tài khoản bệnh nhân chưa được kích hoạt " +
                "hoặc không còn hoạt động.",
                409);
        }

        var content = dto?.Content?.Trim();

        if (string.IsNullOrWhiteSpace(content))
        {
            return ApiResponse<ChatMutationDto>.Fail(
                "Nội dung tin nhắn không được để trống.",
                400);
        }

        if (content.Length > MaxMessageLength)
        {
            return ApiResponse<ChatMutationDto>.Fail(
                $"Tin nhắn tối đa {MaxMessageLength} ký tự.",
                400);
        }

        // ==================== CREATE MESSAGE ====================

        var message = new ChatMessage
        {
            PatientId = patient.Id,

            // Không lấy các thuộc tính này từ DTO.

            SenderUserId = actor.UserId,

            SenderRole = actor.Role,

            Content = content,

            SentAtUtc = DateTime.UtcNow,

            IsRead = false,

            ReadAtUtc = null,

            ReadByUserId = null
        };

        await repo.AddAsync(
            message,
            ct);

        await repo.SaveChangesAsync(ct);

        // Chỉ trả về thành công sau khi Database
        // đã lưu tin nhắn.

        var result = new ChatMutationDto
        {
            PatientId = patient.Id,

            PatientUserId = patient.UserId,

            Message = MapMessage(
                message,
                actor,
                patient.FullName)
        };

        return ApiResponse<ChatMutationDto>.Ok(
            result,
            "Gửi tin nhắn thành công.");
    }

    // =====================================================
    // MARK MESSAGES AS READ
    // =====================================================

    public async Task<ApiResponse<ChatMutationDto>>
        MarkAsReadAsync(
            ChatActor actor,
            int? patientId,
            MarkChatMessagesReadDto dto,
            CancellationToken ct = default)
    {
        var access =
            await ResolveConversationAsync(
                actor,
                patientId,
                ReadPermission,
                ct);

        if (access.Patient is null)
        {
            return ApiResponse<ChatMutationDto>.Fail(
                access.Error,
                access.StatusCode);
        }

        var patient = access.Patient;

        if (dto?.MessageIds is null ||
            dto.MessageIds.Count == 0)
        {
            return ApiResponse<ChatMutationDto>.Fail(
                "Vui lòng cung cấp danh sách tin nhắn đã đọc.",
                400);
        }

        if (dto.MessageIds.Count > MaxReadMessageIds ||
            dto.MessageIds.Any(x => x <= 0))
        {
            return ApiResponse<ChatMutationDto>.Fail(
                "Danh sách mã tin nhắn không hợp lệ.",
                400);
        }

        var messageIds = dto.MessageIds

            .Distinct()

            .ToArray();

        // Chỉ đánh dấu các tin nhắn từ phía đối diện
        // và thuộc đúng cuộc trò chuyện.

        var marked = await repo.MarkAsReadAsync(
            patient.Id,
            IncomingRole(actor),
            messageIds,
            actor.UserId,
            DateTime.UtcNow,
            ct);

        var result = new ChatMutationDto
        {
            PatientId = patient.Id,

            PatientUserId = patient.UserId,

            MarkedCount = marked
        };

        return ApiResponse<ChatMutationDto>.Ok(
            result,
            "Đã cập nhật trạng thái đọc tin nhắn.");
    }

    // =====================================================
    // RECEPTIONIST SHARED INBOX
    // =====================================================

    public async Task<ApiResponse<ChatInboxDto>>
        GetInboxAsync(
            ChatActor actor,
            string? search,
            string? filter,
            int page,
            int pageSize,
            CancellationToken ct = default)
    {
        if (actor.Role != ChatSenderRole.Receptionist ||

            !await HasAccessAsync(
                actor,
                ReadPermission,
                ct))
        {
            return ApiResponse<ChatInboxDto>.Fail(
                "Chỉ lễ tân được truy cập hộp thư chung.",
                403);
        }

        if (page < 1 ||
            page > 10000 ||
            pageSize < 1 ||
            pageSize > MaxInboxPageSize)
        {
            return ApiResponse<ChatInboxDto>.Fail(
                "Thông tin phân trang không hợp lệ.",
                400);
        }

        search = string.IsNullOrWhiteSpace(search)

            ? null

            : search.Trim();

        if (search?.Length > 100)
        {
            return ApiResponse<ChatInboxDto>.Fail(
                "Từ khóa tìm kiếm tối đa 100 ký tự.",
                400);
        }

        filter = string.IsNullOrWhiteSpace(filter)

            ? "all"

            : filter.Trim().ToLowerInvariant();

        if (filter is not
            ("all" or
             "unread" or
             "unanswered" or
             "answered"))
        {
            return ApiResponse<ChatInboxDto>.Fail(
                "Bộ lọc hộp thư không hợp lệ.",
                400);
        }

        var rows = await repo.GetInboxAsync(
            search,
            filter,
            (page - 1) * pageSize,
            pageSize + 1,
            ct);

        var result = new ChatInboxDto
        {
            Page = page,

            PageSize = pageSize,

            HasMore = rows.Count > pageSize,

            Items = rows

                .Take(pageSize)

                .Select(MapInbox)

                .ToList(),

            UnreadCount =
                await repo.CountUnreadAsync(
                    null,
                    ChatSenderRole.Patient,
                    ct),

            UnreadConversationCount =
                await repo.CountUnreadConversationsAsync(
                    null,
                    ChatSenderRole.Patient,
                    ct),

            UnansweredConversationCount =
                await repo.CountUnansweredConversationsAsync(
                    ct)
        };

        return ApiResponse<ChatInboxDto>.Ok(
            result,
            "Lấy hộp thư chung thành công.");
    }

    // =====================================================
    // UNREAD COUNT
    // =====================================================

    public async Task<ApiResponse<ChatUnreadCountDto>>
        GetUnreadCountAsync(
            ChatActor actor,
            CancellationToken ct = default)
    {
        if (!await HasAccessAsync(
                actor,
                ReadPermission,
                ct))
        {
            return ApiResponse<ChatUnreadCountDto>.Fail(
                "Bạn không có quyền sử dụng Chatbox.",
                403);
        }

        int? patientId = null;

        if (actor.Role == ChatSenderRole.Patient)
        {
            var patient =
                await repo.GetPatientByUserIdAsync(
                    actor.UserId,
                    ct);

            if (patient is null)
            {
                return ApiResponse<ChatUnreadCountDto>.Fail(
                    "Không tìm thấy hồ sơ bệnh nhân.",
                    403);
            }

            patientId = patient.Id;
        }

        var incomingRole = IncomingRole(actor);

        var result = new ChatUnreadCountDto
        {
            Count = await repo.CountUnreadAsync(
                patientId,
                incomingRole,
                ct),

            ConversationCount =
                await repo.CountUnreadConversationsAsync(
                    patientId,
                    incomingRole,
                    ct),

            UnansweredConversationCount =
                actor.Role == ChatSenderRole.Receptionist

                    ? await repo.CountUnansweredConversationsAsync(
                        ct)

                    : 0
        };

        return ApiResponse<ChatUnreadCountDto>.Ok(
            result,
            "Lấy số lượng tin nhắn chưa đọc thành công.");
    }
}