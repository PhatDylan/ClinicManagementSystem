using Hospital.BlazorServer.Models;

using Microsoft.AspNetCore.Components.Authorization;

namespace Hospital.BlazorServer.Services;

public sealed class ClinicChatClient(HospitalApiClient api, AuthenticationStateProvider authentication)
{
    private const string BaseUrl = "api/chat";

    public async Task<string> TokenAsync()
    {
        var state =
            await authentication.GetAuthenticationStateAsync();

        return state.User.FindFirst("access_token")?.Value

            ?? throw new InvalidOperationException(
                "Phiên đăng nhập đã hết hạn.");
    }

    private static string ConversationUrl(
        int? patientId)
    {
        return patientId.HasValue

            ? $"{BaseUrl}/patients/{patientId.Value}"

            : $"{BaseUrl}/me";
    }

    // ==================== HISTORY ====================

    public async Task<ChatHistoryRow> GetHistoryAsync(
        int? patientId = null,
        int? beforeId = null,
        CancellationToken ct = default)
    {
        var token = await TokenAsync();

        var path =
            $"{ConversationUrl(patientId)}/messages?pageSize=50";

        if (beforeId.HasValue)
            path += $"&beforeId={beforeId.Value}";

        return await api.GetAsync<ChatHistoryRow>(
            path,
            token,
            ct)

            ?? throw new InvalidOperationException(
                "API không trả lịch sử tin nhắn.");
    }

    // ==================== SEND ====================

    public async Task<ChatMutationRow> SendAsync(
        int? patientId,
        string content,
        CancellationToken ct = default)
    {
        var token = await TokenAsync();

        return await api.PostAsync<ChatMutationRow>(
            $"{ConversationUrl(patientId)}/messages",
            new
            {
                content = content.Trim()
            },
            token,
            ct: ct)

            ?? throw new InvalidOperationException(
                "Chưa xác nhận được kết quả gửi tin nhắn.");
    }

    // ==================== READ ====================

    public async Task<ChatMutationRow> MarkReadAsync(
        int? patientId,
        IReadOnlyCollection<int> messageIds,
        CancellationToken ct = default)
    {
        var token = await TokenAsync();

        return await api.PatchAsync<ChatMutationRow>(
            $"{ConversationUrl(patientId)}/read",
            new
            {
                messageIds = messageIds.ToArray()
            },
            token,
            ct: ct)

            ?? throw new InvalidOperationException(
                "Chưa xác nhận được trạng thái đã đọc.");
    }

    // ==================== SHARED INBOX ====================

    public async Task<ChatInboxRow> GetInboxAsync(
        string search,
        string filter,
        int page = 1,
        CancellationToken ct = default)
    {
        var token = await TokenAsync();

        var path =
            $"{BaseUrl}/inbox" +
            $"?page={page}&pageSize=30" +
            $"&filter={Uri.EscapeDataString(filter)}" +
            $"&search={Uri.EscapeDataString(search.Trim())}";

        return await api.GetAsync<ChatInboxRow>(
            path,
            token,
            ct)

            ?? throw new InvalidOperationException(
                "API không trả danh sách hộp thư.");
    }

    // ==================== UNREAD COUNT ====================

    public async Task<ChatUnreadCountRow> GetUnreadAsync(
        bool isReceptionist,
        CancellationToken ct = default)
    {
        var token = await TokenAsync();

        var path = isReceptionist

            ? $"{BaseUrl}/inbox/unread-count"

            : $"{BaseUrl}/me/unread-count";

        return await api.GetAsync<ChatUnreadCountRow>(
            path,
            token,
            ct)

            ?? throw new InvalidOperationException(
                "Không tải được số tin nhắn chưa đọc.");
    }

    // ==================== PRESENCE ====================

    public async Task<bool> GetPresenceAsync(
        int? patientId = null,
        CancellationToken ct = default)
    {
        var token = await TokenAsync();

        var path = patientId.HasValue

            ? $"{BaseUrl}/presence/patients/{patientId.Value}"

            : $"{BaseUrl}/presence/receptionists";

        var result =
            await api.GetAsync<ChatPresenceRow>(
                path,
                token,
                ct);

        return result?.IsOnline

            ?? throw new InvalidOperationException(
                "Không xác định được trạng thái kết nối.");
    }
}