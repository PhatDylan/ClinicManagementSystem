using Hospital.Domain.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class ChatRepository(HospitalDbContext db) : IChatRepository
{
    // =====================================================
    // AUTHORIZATION
    // =====================================================

    public async Task<bool> HasAccessAsync(
        ChatActor actor,
        string permission,
        CancellationToken ct = default)
    {
        var roleName = actor.Role switch
        {
            ChatSenderRole.Patient => "Patient",

            ChatSenderRole.Receptionist => "Receptionist",

            _ => ""
        };

        if (string.IsNullOrWhiteSpace(roleName))
            return false;

        var query = db.Users

            .AsNoTracking()

            .Where(u =>

                u.Id == actor.UserId &&

                u.IsActive &&

                u.TokenVersion == actor.TokenVersion)

            .Where(u => u.UserRoles.Any(ur =>

                ur.Role.RoleName == roleName &&

                ur.Role.RolePermissions.Any(rp =>

                    rp.Permission.PermissionName
                        == permission)));

        // ==================== PATIENT ====================

        if (actor.Role == ChatSenderRole.Patient)
        {
            return await query.AnyAsync(
                u => u.Patient != null,
                ct);
        }

        // ==================== RECEPTIONIST ====================

        return await query.AnyAsync(
            u =>
                u.StaffProfile != null &&
                u.StaffProfile.IsActive,
            ct);
    }

    // =====================================================
    // PATIENT QUERY
    // =====================================================

    private IQueryable<ChatPatientInfo> PatientQuery()
    {
        return db.Patients

            .AsNoTracking()

            .Select(p => new ChatPatientInfo
            {
                Id = p.Id,

                UserId = p.UserId,

                FullName = p.FullName,

                Phone = p.Phone,

                CanReceiveMessages =

                    p.UserId != null &&

                    p.User != null &&

                    p.User.IsActive &&

                    p.User.UserRoles.Any(ur =>
                        ur.Role.RoleName == "Patient")
            });
    }

    public Task<ChatPatientInfo?>
        GetPatientByUserIdAsync(
            int userId,
            CancellationToken ct = default)
    {
        return PatientQuery()

            .FirstOrDefaultAsync(
                p => p.UserId == userId,
                ct);
    }

    public Task<ChatPatientInfo?> GetPatientAsync(
        int patientId,
        CancellationToken ct = default)
    {
        return PatientQuery()

            .FirstOrDefaultAsync(
                p => p.Id == patientId,
                ct);
    }

    // =====================================================
    // CHAT HISTORY
    // =====================================================

    public Task<List<ChatMessage>> GetMessagesAsync(
        int patientId,
        int? beforeId,
        int take,
        CancellationToken ct = default)
    {
        var query = db.ChatMessages

            .AsNoTracking()

            .Where(m => m.PatientId == patientId);

        // Khi cuộn lên trên:
        // lấy các tin nhắn có ID nhỏ hơn
        // tin nhắn cũ nhất đang hiển thị.

        if (beforeId.HasValue)
        {
            query = query.Where(m =>
                m.Id < beforeId.Value);
        }

        return query

            .OrderByDescending(m => m.Id)

            .Take(take)

            .ToListAsync(ct);
    }

    // =====================================================
    // LATEST MESSAGE OF EACH CONVERSATION
    // =====================================================

    private IQueryable<ChatMessage> LatestMessagesQuery()
    {
        var messages = db.ChatMessages.AsNoTracking();

        var latestIds = messages

            .GroupBy(m => m.PatientId)

            .Select(g => new
            {
                PatientId = g.Key,

                LastMessageId = g.Max(m => m.Id)
            });

        return

            from message in messages

            join latest in latestIds

                on message.Id equals latest.LastMessageId

            select message;
    }

    // =====================================================
    // SHARED INBOX
    // =====================================================

    public Task<List<ChatInboxReadModel>> GetInboxAsync(
        string? search,
        string filter,
        int skip,
        int take,
        CancellationToken ct = default)
    {
        var query = LatestMessagesQuery();

        // ==================== SEARCH ====================

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().TrimStart('#');

            query = query.Where(m =>

                m.Patient.FullName.Contains(keyword) ||

                m.PatientId.ToString().Contains(keyword) ||

                (
                    m.Patient.Phone != null &&

                    m.Patient.Phone.Contains(keyword)
                ));
        }

        // ==================== FILTER ====================

        query = filter switch
        {
            "unread" => query.Where(m =>

                db.ChatMessages.Any(x =>

                    x.PatientId == m.PatientId &&

                    x.SenderRole ==
                        ChatSenderRole.Patient &&

                    !x.IsRead)),

            "unanswered" => query.Where(m =>

                m.SenderRole ==
                    ChatSenderRole.Patient),

            "answered" => query.Where(m =>

                m.SenderRole ==
                    ChatSenderRole.Receptionist),

            _ => query
        };

        // ==================== PROJECT INBOX ====================

        return query

            .OrderByDescending(m => m.Id)

            .Skip(skip)

            .Take(take)

            .Select(m => new ChatInboxReadModel
            {
                PatientId = m.PatientId,

                PatientName = m.Patient.FullName,

                PatientPhone = m.Patient.Phone,

                LastMessageId = m.Id,

                LastMessage = m.Content.Length > 180

                    ? m.Content.Substring(0, 180) + "..."

                    : m.Content,

                LastSenderRole = m.SenderRole,

                LastMessageAtUtc = m.SentAtUtc,

                UnreadCount = db.ChatMessages.Count(x =>

                    x.PatientId == m.PatientId &&

                    x.SenderRole ==
                        ChatSenderRole.Patient &&

                    !x.IsRead),

                CanReceiveMessages =

                    m.Patient.UserId != null &&

                    m.Patient.User != null &&

                    m.Patient.User.IsActive &&

                    m.Patient.User.UserRoles.Any(ur =>
                        ur.Role.RoleName == "Patient")
            })

            .ToListAsync(ct);
    }

    // =====================================================
    // UNREAD QUERY
    // =====================================================

    private IQueryable<ChatMessage> UnreadQuery(
        int? patientId,
        ChatSenderRole incomingRole)
    {
        var query = db.ChatMessages

            .AsNoTracking()

            .Where(m =>

                m.SenderRole == incomingRole &&

                !m.IsRead);

        if (patientId.HasValue)
        {
            query = query.Where(m =>
                m.PatientId == patientId.Value);
        }

        return query;
    }

    public Task<int> CountUnreadAsync(
        int? patientId,
        ChatSenderRole incomingRole,
        CancellationToken ct = default)
    {
        return UnreadQuery(
                patientId,
                incomingRole)

            .CountAsync(ct);
    }

    public Task<int> CountUnreadConversationsAsync(
        int? patientId,
        ChatSenderRole incomingRole,
        CancellationToken ct = default)
    {
        return UnreadQuery(
                patientId,
                incomingRole)

            .Select(m => m.PatientId)

            .Distinct()

            .CountAsync(ct);
    }

    public Task<int> CountUnansweredConversationsAsync(
        CancellationToken ct = default)
    {
        return LatestMessagesQuery()

            .CountAsync(
                m => m.SenderRole ==
                    ChatSenderRole.Patient,
                ct);
    }

    // =====================================================
    // ADD MESSAGE
    // =====================================================

    public async Task AddAsync(
        ChatMessage message,
        CancellationToken ct = default)
    {
        await db.ChatMessages.AddAsync(
            message,
            ct);
    }

    public async Task SaveChangesAsync(
        CancellationToken ct = default)
    {
        await db.SaveChangesAsync(ct);
    }

    // =====================================================
    // MARK MESSAGES AS READ
    // =====================================================

    public Task<int> MarkAsReadAsync(
        int patientId,
        ChatSenderRole incomingRole,
        IReadOnlyCollection<int> messageIds,
        int readerUserId,
        DateTime readAtUtc,
        CancellationToken ct = default)
    {
        var ids = messageIds.ToArray();

        // ExecuteUpdateAsync cập nhật trực tiếp SQL Server.
        //
        // Nếu nhiều lễ tân cùng đọc một tin nhắn,
        // chỉ lần cập nhật đầu tiên được ghi nhận.

        return db.ChatMessages

            .Where(m =>

                m.PatientId == patientId &&

                m.SenderRole == incomingRole &&

                !m.IsRead &&

                ids.Contains(m.Id))

            .ExecuteUpdateAsync(

                setters => setters

                    .SetProperty(
                        m => m.IsRead,
                        true)

                    .SetProperty(
                        m => m.ReadAtUtc,
                        (DateTime?)readAtUtc)

                    .SetProperty(
                        m => m.ReadByUserId,
                        (int?)readerUserId),

                ct);
    }
}