using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;

namespace Hospital.Application.Interfaces;

public interface IEmailService
{
    // ==================== ACCOUNT OTP ====================

    Task SendOtpAsync(
        string recipientEmail,
        string recipientName,
        string otpCode,
        AccountOtpPurpose purpose,
        CancellationToken ct = default);

    // ==================== FOLLOW-UP REMINDER ====================

    Task SendFollowUpReminderAsync(
        FollowUpReminderEmail reminder,
        string? appointmentUrl,
        CancellationToken ct = default);

    Task SendAppointmentChangeNotificationAsync(
        string recipientEmail,
        string recipientName,
        int appointmentId,
        string message,
        CancellationToken ct = default);
}