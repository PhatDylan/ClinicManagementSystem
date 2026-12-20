// using System.Globalization;
// using System.Linq;
// using System.Net;
// using System.Text.RegularExpressions;

// using Hospital.Application.Interfaces;
// using Hospital.Domain.Enums;
// using Hospital.Domain.Interfaces;

// using MailKit;
// using MailKit.Net.Smtp;
// using MailKit.Security;
// using MimeKit;

// namespace Hospital.Infrastructure.Email;

// public sealed class EmailService(
//     EmailSettings settings)
//     : IEmailService
// {
//     private static readonly CultureInfo VietnamCulture =
//         CultureInfo.GetCultureInfo("vi-VN");

//     // =====================================================
//     // SEND OTP
//     // =====================================================

//     public async Task SendOtpAsync(
//         string recipientEmail,
//         string otpCode,
//         AccountOtpPurpose purpose,
//         CancellationToken ct = default)
//     {
//         if (string.IsNullOrWhiteSpace(otpCode) ||
//             !Regex.IsMatch(
//                 otpCode,
//                 @"\A[0-9]{6}\z"))
//         {
//             throw new ArgumentException(
//                 "OTP phải gồm đúng 6 chữ số.",
//                 nameof(otpCode));
//         }

//         var title = purpose switch
//         {
//             AccountOtpPurpose.VerifyEmail =>
//                 "Xác minh Email khôi phục",

//             AccountOtpPurpose.ResetPassword =>
//                 "Đặt lại mật khẩu",

//             _ => throw new ArgumentOutOfRangeException(
//                 nameof(purpose))
//         };

//         var description = purpose switch
//         {
//             AccountOtpPurpose.VerifyEmail =>
//                 "Bạn đang yêu cầu xác minh địa chỉ Email " +
//                 "khôi phục cho tài khoản của mình.",

//             AccountOtpPurpose.ResetPassword =>
//                 "Bạn đang yêu cầu đặt lại mật khẩu " +
//                 "cho tài khoản của mình.",

//             _ => throw new ArgumentOutOfRangeException(
//                 nameof(purpose))
//         };

//         var textBody = $"""
//             PHÒNG KHÁM ĐA KHOA AN NHIÊN

//             {title}

//             Xin chào,

//             {description}

//             Mã xác minh của bạn là: {otpCode}

//             Mã có hiệu lực trong tối đa 5 phút.

//             Không chia sẻ mã xác minh với bất kỳ ai,
//             kể cả nhân viên phòng khám.

//             Nếu bạn không thực hiện yêu cầu này,
//             vui lòng bỏ qua Email.

//             Trân trọng,
//             Phòng khám Đa khoa An Nhiên
//             """;

//         var htmlBody = BuildOtpHtml(
//             title,
//             description,
//             otpCode);

//         await SendEmailAsync(
//             recipientEmail,
//             $"[An Nhiên] {title}",
//             textBody,
//             htmlBody,
//             ct);
//     }

//     // =====================================================
//     // SEND FOLLOW-UP REMINDER
//     // =====================================================

//     public async Task SendFollowUpReminderAsync(
//         FollowUpReminderEmail reminder,
//         string? appointmentUrl,
//         CancellationToken ct = default)
//     {
//         ArgumentNullException.ThrowIfNull(reminder);

//         var localDate = DateTime.SpecifyKind(
//                 reminder.AppointmentDateUtc,
//                 DateTimeKind.Utc)
//             .AddHours(7);

//         var dateLabel = localDate.ToString(
//             "dd/MM/yyyy",
//             VietnamCulture);

//         var timeLabel = localDate.ToString(
//             "HH:mm - dddd, dd/MM/yyyy",
//             VietnamCulture);

//         var room = string.IsNullOrWhiteSpace(
//             reminder.ClinicRoom)

//             ? "Vui lòng liên hệ quầy lễ tân."

//             : reminder.ClinicRoom.Trim();

//         var safeUrl =
//             ValidateAppointmentUrl(appointmentUrl);

//         var subject =
//             $"[An Nhiên] Nhắc lịch tái khám ngày {dateLabel}";

//         var textBody = $"""
//             PHÒNG KHÁM ĐA KHOA AN NHIÊN

//             NHẮC LỊCH TÁI KHÁM TỰ ĐỘNG

//             Kính chào Quý khách,

//             Phòng khám xin nhắc Quý khách về lịch tái khám
//             đã được xác nhận.

//             Bác sĩ phụ trách: BS. {reminder.DoctorName}
//             Thời gian khám: {timeLabel}
//             Mã lịch hẹn: #{reminder.AppointmentId}
//             Phòng khám: {room}

//             Vui lòng đăng nhập Cổng bệnh nhân để kiểm tra
//             thông tin mới nhất và lời dặn của bác sĩ.

//             {safeUrl ?? ""}

//             Quý khách vui lòng đến trước giờ khám
//             khoảng 15 phút để làm thủ tục tại quầy lễ tân.

//             Nếu cần thay đổi lịch, vui lòng liên hệ phòng khám.

//             Trân trọng,
//             Phòng khám Đa khoa An Nhiên

//             Đây là Email được gửi tự động.
//             """;

//         var htmlBody = BuildFollowUpHtml(
//             reminder,
//             dateLabel,
//             timeLabel,
//             room,
//             safeUrl);

//         await SendEmailAsync(
//             reminder.RecipientEmail,
//             subject,
//             textBody,
//             htmlBody,
//             ct);
//     }

//     // =====================================================
//     // SHARED SMTP SERVICE
//     // =====================================================

//     private async Task SendEmailAsync(
//         string recipientEmail,
//         string subject,
//         string textBody,
//         string htmlBody,
//         CancellationToken ct)
//     {
//         ValidateSettings();

//         // ==================== VALIDATE RECIPIENT ====================

//         if (string.IsNullOrWhiteSpace(recipientEmail) ||
//             !MailboxAddress.TryParse(
//                 recipientEmail,
//                 out var recipient))
//         {
//             throw new ArgumentException(
//                 "Email người nhận không hợp lệ.",
//                 nameof(recipientEmail));
//         }

//         // ==================== MIME MESSAGE ====================

//         var message = new MimeMessage();

//         message.From.Add(
//             new MailboxAddress(
//                 settings.SenderName,
//                 settings.SenderEmail));

//         message.To.Add(recipient);

//         message.Subject = subject;

//         message.Body = new BodyBuilder
//         {
//             TextBody = textBody,

//             HtmlBody = htmlBody

//         }.ToMessageBody();

//         // ==================== TIMEOUT ====================

//         using var timeout =
//             CancellationTokenSource.CreateLinkedTokenSource(ct);

//         timeout.CancelAfter(
//             TimeSpan.FromSeconds(
//                 settings.TimeoutSeconds));

//         var token = timeout.Token;

//         // ==================== SMTP CLIENT ====================

//         using var client = new SmtpClient
//         {
//             Timeout =
//                 settings.TimeoutSeconds * 1000
//         };

//         var socketOptions = settings.Port switch
//         {
//             465 => SecureSocketOptions.SslOnConnect,

//             587 => SecureSocketOptions.StartTls,

//             _ => throw new InvalidOperationException(
//                 "Cổng SMTP không được hỗ trợ.")
//         };

//         // ==================== CONNECT ====================

//         await client.ConnectAsync(
//             settings.Host,
//             settings.Port,
//             socketOptions,
//             token);

//         // ==================== AUTHENTICATE ====================

//         await client.AuthenticateAsync(
//             settings.Username,
//             settings.Password,
//             token);

//         // =====================================================
//         // SEND EMAIL - FIX MAILKIT 5 / CS1503
//         // =====================================================

//         var request = new SendRequest(message);

//         var result = await client.SendAsync(
//             request,
//             cancellationToken: token);

//         // Kiểm tra SMTP có chấp nhận người nhận hay không.

//         if (!result.AcceptedRecipients.Any() ||
//             result.RejectedRecipients.Any())
//         {
//             throw new InvalidOperationException(
//                 "SMTP Server không chấp nhận Email.");
//         }

//         // ==================== DISCONNECT ====================

//         try
//         {
//             await client.DisconnectAsync(
//                 true,
//                 token);
//         }
//         catch
//         {
//             // Email đã được SMTP chấp nhận.
//             // Không báo gửi thất bại chỉ vì Disconnect lỗi.
//         }
//     }

//     // =====================================================
//     // OTP HTML TEMPLATE
//     // =====================================================

//     private static string BuildOtpHtml(
//         string title,
//         string description,
//         string otpCode)
//     {
//         var content = $"""
//             <h2 style="margin:0 0 20px;
//                        color:#173e65;
//                        font-size:23px;">
//                 {H(title)}
//             </h2>

//             <p>Xin chào,</p>

//             <p>{H(description)}</p>

//             <div style="margin:26px 0;
//                         padding:24px 12px;
//                         text-align:center;
//                         background:#edf5fc;
//                         border:1px solid #d4e5f6;
//                         border-radius:12px;">

//                 <div style="font-size:12px;
//                             font-weight:bold;
//                             color:#587b9b;
//                             letter-spacing:1.5px;">
//                     MÃ XÁC MINH
//                 </div>

//                 <div style="margin:15px 0;
//                             color:#1769aa;
//                             font-size:36px;
//                             font-weight:bold;
//                             letter-spacing:9px;">
//                     {H(otpCode)}
//                 </div>

//                 <div style="font-size:12px;
//                             color:#71869b;">
//                     Hiệu lực tối đa 5 phút
//                 </div>

//             </div>

//             <div style="padding:15px;
//                         border:1px solid #e9dfbd;
//                         border-radius:9px;
//                         background:#fff9e9;
//                         color:#8d6c27;
//                         font-size:12px;">

//                 <strong>Lưu ý bảo mật:</strong>

//                 Không chia sẻ mã xác minh với bất kỳ ai,
//                 kể cả nhân viên phòng khám.

//             </div>

//             <p style="margin-top:24px;
//                       color:#71869b;">

//                 Nếu bạn không thực hiện yêu cầu này,
//                 vui lòng bỏ qua Email.

//             </p>
//             """;

//         return BuildLayout(
//             title,
//             "HỆ THỐNG BẢO MẬT TÀI KHOẢN",
//             content);
//     }

//     // =====================================================
//     // FOLLOW-UP HTML TEMPLATE
//     // =====================================================

//     private static string BuildFollowUpHtml(
//         FollowUpReminderEmail reminder,
//         string dateLabel,
//         string timeLabel,
//         string room,
//         string? appointmentUrl)
//     {
//         var button = appointmentUrl is null

//             ? """
//                 <p style="text-align:center;
//                           color:#1769aa;">

//                     Vui lòng đăng nhập Cổng bệnh nhân
//                     để xem chi tiết lịch hẹn.

//                 </p>
//                 """

//             : $"""
//                 <table role="presentation"
//                        width="100%"
//                        cellspacing="0"
//                        cellpadding="0"
//                        style="margin:26px 0;">

//                     <tr>
//                         <td align="center">

//                             <a href="{H(appointmentUrl)}"
//                                style="display:inline-block;
//                                       padding:14px 25px;
//                                       border-radius:25px;
//                                       background:#155589;
//                                       color:#ffffff;
//                                       text-decoration:none;
//                                       font-weight:bold;
//                                       font-size:13px;">

//                                 XEM CHI TIẾT LỊCH HẸN &#8594;

//                             </a>

//                         </td>
//                     </tr>

//                 </table>
//                 """;

//         var content = $"""
//             <h2 style="margin:0 0 20px;
//                        color:#173e65;
//                        font-size:23px;">

//                 Nhắc lịch tái khám

//             </h2>

//             <p>
//                 <strong>Kính chào Quý khách,</strong>
//             </p>

//             <p>
//                 Phòng khám Đa khoa An Nhiên xin nhắc
//                 Quý khách về lịch tái khám đã được xác nhận
//                 vào ngày <strong>{H(dateLabel)}</strong>.
//             </p>

//             <table role="presentation"
//                    width="100%"
//                    cellspacing="0"
//                    cellpadding="0"
//                    style="margin:20px 0;
//                           background:#f3f7fb;
//                           border:1px solid #dce6ef;
//                           border-radius:10px;
//                           font-size:13px;">

//                 {DetailRow(
//                     "Bác sĩ phụ trách",
//                     $"BS. {reminder.DoctorName}")}

//                 {DetailRow(
//                     "Thời gian khám",
//                     timeLabel)}

//                 {DetailRow(
//                     "Mã lịch hẹn",
//                     $"#{reminder.AppointmentId}")}

//                 {DetailRow(
//                     "Phòng khám",
//                     room)}

//             </table>

//             <div style="padding:16px;
//                         background:#fff9e9;
//                         border:1px solid #e9dfbd;
//                         border-radius:9px;
//                         color:#8d6c27;
//                         font-size:13px;">

//                 <strong>LƯU Ý TỪ BÁC SĨ</strong>

//                 <p style="margin:8px 0 0;">

//                     Vui lòng đăng nhập Cổng bệnh nhân
//                     để xem lời dặn và hướng dẫn chuẩn bị
//                     trước khi tái khám.

//                 </p>

//             </div>

//             {button}

//             <p style="border-top:1px solid #dce6ef;
//                       padding-top:20px;">

//                 Quý khách vui lòng đến trước giờ khám
//                 khoảng 15 phút để làm thủ tục tiếp nhận
//                 tại quầy lễ tân.

//             </p>

//             <p style="color:#71869b;
//                       font-size:13px;">

//                 Nếu cần đổi lịch, vui lòng liên hệ phòng khám.
//                 Thông tin mới nhất được cập nhật trên
//                 Cổng bệnh nhân.

//             </p>
//             """;

//         return BuildLayout(
//             "Nhắc lịch tái khám",
//             "HỆ THỐNG NHẮC LỊCH TỰ ĐỘNG",
//             content);
//     }

//     // =====================================================
//     // EMAIL DETAIL ROW
//     // =====================================================

//     private static string DetailRow(
//         string label,
//         string value)
//     {
//         return $"""
//             <tr>

//                 <td style="padding:12px 15px;
//                            width:36%;
//                            color:#71869b;
//                            vertical-align:top;">

//                     {H(label)}

//                 </td>

//                 <td style="padding:12px 15px;
//                            color:#173e65;
//                            font-weight:bold;">

//                     {H(value)}

//                 </td>

//             </tr>
//             """;
//     }

//     // =====================================================
//     // SHARED EMAIL LAYOUT
//     // =====================================================

//     private static string BuildLayout(
//         string title,
//         string subtitle,
//         string content)
//     {
//         return $"""
//             <!DOCTYPE html>
//             <html lang="vi">

//             <head>

//                 <meta charset="UTF-8">

//                 <meta name="viewport"
//                       content="width=device-width, initial-scale=1.0">

//                 <title>{H(title)}</title>

//             </head>

//             <body style="margin:0;
//                          padding:24px 12px;
//                          background:#f0f5fa;
//                          font-family:Arial,sans-serif;
//                          color:#173e65;">

//                 <table role="presentation"
//                        width="100%"
//                        cellspacing="0"
//                        cellpadding="0">

//                     <tr>
//                         <td align="center">

//                             <table role="presentation"
//                                    width="100%"
//                                    cellspacing="0"
//                                    cellpadding="0"
//                                    style="max-width:580px;
//                                           background:#ffffff;
//                                           border:1px solid #dce6ef;
//                                           border-radius:14px;">

//                                 <tr>
//                                     <td style="padding:26px 30px;
//                                                background:#143d68;
//                                                color:#ffffff;
//                                                text-align:center;
//                                                border-radius:14px 14px 0 0;">

//                                         <div style="font-size:23px;
//                                                     font-weight:bold;">

//                                             An Nhiên

//                                         </div>

//                                         <div style="margin-top:6px;
//                                                     font-size:11px;
//                                                     letter-spacing:2px;
//                                                     color:#c5def5;">

//                                             PHÒNG KHÁM ĐA KHOA

//                                         </div>

//                                         <div style="margin-top:12px;
//                                                     font-size:10px;
//                                                     color:#c5def5;">

//                                             {H(subtitle)}

//                                         </div>

//                                     </td>
//                                 </tr>

//                                 <tr>
//                                     <td style="padding:30px;
//                                                font-size:14px;
//                                                line-height:1.8;">

//                                         {content}

//                                         <p style="margin-top:24px;">

//                                             Trân trọng,<br>

//                                             <strong>
//                                                 Phòng khám Đa khoa An Nhiên
//                                             </strong>

//                                         </p>

//                                     </td>
//                                 </tr>

//                                 <tr>
//                                     <td style="padding:18px 25px;
//                                                background:#f7f9fc;
//                                                border-top:1px solid #e0e8f0;
//                                                text-align:center;
//                                                color:#8999a8;
//                                                font-size:11px;
//                                                line-height:1.7;">

//                                         Đây là Email tự động từ hệ thống.

//                                         <br>

//                                         Vui lòng không trả lời Email này.

//                                     </td>
//                                 </tr>

//                             </table>

//                         </td>
//                     </tr>

//                 </table>

//             </body>

//             </html>
//             """;
//     }

//     // =====================================================
//     // HTML ENCODING
//     // =====================================================

//     private static string H(string? value)
//     {
//         return WebUtility.HtmlEncode(value ?? "");
//     }

//     // =====================================================
//     // APPOINTMENT URL
//     // =====================================================

//     private static string? ValidateAppointmentUrl(
//         string? value)
//     {
//         if (string.IsNullOrWhiteSpace(value) ||

//             !Uri.TryCreate(
//                 value,
//                 UriKind.Absolute,
//                 out var uri))
//         {
//             return null;
//         }

//         if (uri.Scheme != Uri.UriSchemeHttps &&

//             !(uri.Scheme == Uri.UriSchemeHttp &&
//               uri.IsLoopback))
//         {
//             return null;
//         }

//         if (!string.IsNullOrWhiteSpace(uri.UserInfo))
//             return null;

//         return uri.AbsoluteUri;
//     }

//     // =====================================================
//     // SMTP VALIDATION
//     // =====================================================

//     private void ValidateSettings()
//     {
//         if (string.IsNullOrWhiteSpace(settings.Host) ||

//             string.IsNullOrWhiteSpace(settings.Username) ||

//             string.IsNullOrWhiteSpace(settings.Password) ||

//             string.IsNullOrWhiteSpace(settings.SenderEmail) ||

//             string.IsNullOrWhiteSpace(settings.SenderName))
//         {
//             throw new InvalidOperationException(
//                 "Chưa cấu hình đầy đủ Email SMTP.");
//         }

//         if (!MailboxAddress.TryParse(
//                 settings.SenderEmail,
//                 out _))
//         {
//             throw new InvalidOperationException(
//                 "SenderEmail không hợp lệ.");
//         }

//         if (settings.Port is not (465 or 587))
//         {
//             throw new InvalidOperationException(
//                 "SMTP phải sử dụng cổng 465 hoặc 587.");
//         }

//         if (settings.TimeoutSeconds is < 5 or > 60)
//         {
//             throw new InvalidOperationException(
//                 "Email TimeoutSeconds phải từ 5 đến 60.");
//         }
//     }
// }

using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;

using Hospital.Application.Interfaces;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;

using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Hospital.Infrastructure.Email;

public sealed class EmailService(
    EmailSettings settings)
    : IEmailService
{
    private static readonly CultureInfo VietnamCulture =
        CultureInfo.GetCultureInfo("vi-VN");

    // =====================================================
    // SEND OTP - OLD SIGNATURE
    // =====================================================

    public Task SendOtpAsync(
        string recipientEmail,
        string otpCode,
        AccountOtpPurpose purpose,
        CancellationToken ct = default)
    {
        return SendOtpAsync(
            recipientEmail,
            "Quý khách",
            otpCode,
            purpose,
            ct);
    }

    // =====================================================
    // SEND OTP - WITH RECIPIENT NAME
    // =====================================================

    public async Task SendOtpAsync(
        string recipientEmail,
        string recipientName,
        string otpCode,
        AccountOtpPurpose purpose,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(otpCode) ||
            !Regex.IsMatch(
                otpCode,
                @"\A[0-9]{6}\z"))
        {
            throw new ArgumentException(
                "OTP phải gồm đúng 6 chữ số.",
                nameof(otpCode));
        }

        recipientName =
            string.IsNullOrWhiteSpace(recipientName)
                ? "Quý khách"
                : recipientName.Trim();

        var title = purpose switch
        {
            AccountOtpPurpose.VerifyEmail =>
                "Xác minh Email khôi phục",

            AccountOtpPurpose.ResetPassword =>
                "Đặt lại mật khẩu",

            _ => throw new ArgumentOutOfRangeException(
                nameof(purpose))
        };

        var description = purpose switch
        {
            AccountOtpPurpose.VerifyEmail =>
                "Bạn đang yêu cầu xác minh địa chỉ Email " +
                "khôi phục cho tài khoản của mình.",

            AccountOtpPurpose.ResetPassword =>
                "Bạn đang yêu cầu đặt lại mật khẩu " +
                "cho tài khoản của mình.",

            _ => throw new ArgumentOutOfRangeException(
                nameof(purpose))
        };

        var textBody = $"""
            PHÒNG KHÁM ĐA KHOA AN NHIÊN

            {title}

            Xin chào {recipientName},

            {description}

            Mã xác minh của bạn là: {otpCode}

            Mã có hiệu lực trong tối đa 5 phút.

            Lưu ý bảo mật:
            Không chia sẻ mã xác minh với bất kỳ ai,
            kể cả nhân viên phòng khám.

            Nếu bạn không thực hiện yêu cầu này,
            vui lòng bỏ qua Email.

            Trân trọng,
            Phòng khám Đa khoa An Nhiên

            © 2026 Phòng khám Đa khoa An Nhiên
            Hotline: 1900 6000
            120 Phạm Văn Thuận, Biên Hòa, Đồng Nai
            """;

        var htmlBody = BuildOtpHtml(
            title,
            description,
            otpCode,
            recipientName);

        await SendEmailAsync(
            recipientEmail,
            $"[An Nhiên] {title}",
            textBody,
            htmlBody,
            ct);
    }

    // =====================================================
    // SEND FOLLOW-UP REMINDER
    // =====================================================

    public async Task SendFollowUpReminderAsync(
        FollowUpReminderEmail reminder,
        string? appointmentUrl,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(reminder);

        var localDate = DateTime.SpecifyKind(
                reminder.AppointmentDateUtc,
                DateTimeKind.Utc)
            .AddHours(7);

        var dateLabel = localDate.ToString(
            "dd/MM/yyyy",
            VietnamCulture);

        var timeLabel = localDate.ToString(
            "HH:mm - dddd, dd/MM/yyyy",
            VietnamCulture);

        var room = string.IsNullOrWhiteSpace(
            reminder.ClinicRoom)
            ? "Vui lòng liên hệ quầy lễ tân."
            : reminder.ClinicRoom.Trim();

        var safeUrl =
            ValidateAppointmentUrl(appointmentUrl);

        var subject =
            $"[An Nhiên] Nhắc lịch tái khám ngày {dateLabel}";

        var textBody = $"""
            PHÒNG KHÁM ĐA KHOA AN NHIÊN

            NHẮC LỊCH TÁI KHÁM TỰ ĐỘNG

            Kính chào Quý khách,

            Phòng khám xin nhắc Quý khách về lịch tái khám
            đã được xác nhận.

            Bác sĩ phụ trách: BS. {reminder.DoctorName}
            Thời gian khám: {timeLabel}
            Mã lịch hẹn: #{reminder.AppointmentId}
            Phòng khám: {room}

            Vui lòng đăng nhập Cổng bệnh nhân để kiểm tra
            thông tin mới nhất và lời dặn của bác sĩ.

            {safeUrl ?? ""}

            Quý khách vui lòng đến trước giờ khám
            khoảng 15 phút để làm thủ tục tại quầy lễ tân.

            Nếu cần thay đổi lịch, vui lòng liên hệ phòng khám.

            Trân trọng,
            Phòng khám Đa khoa An Nhiên

            Đây là Email được gửi tự động.
            """;

        var htmlBody = BuildFollowUpHtml(
            reminder,
            dateLabel,
            timeLabel,
            room,
            safeUrl);

        await SendEmailAsync(
            reminder.RecipientEmail,
            subject,
            textBody,
            htmlBody,
            ct);
    }

    public async Task SendAppointmentChangeNotificationAsync(
        string recipientEmail,
        string recipientName,
        int appointmentId,
        string message,
        CancellationToken ct = default)
    {
        recipientName = string.IsNullOrWhiteSpace(recipientName)
            ? "Quý khách"
            : recipientName.Trim();

        var subject =
            $"[An Nhiên] Cập nhật lịch hẹn #{appointmentId}";
        var textBody = $"""
            PHÒNG KHÁM ĐA KHOA AN NHIÊN

            Xin chào {recipientName},

            {message}

            Vui lòng đăng nhập Cổng bệnh nhân để kiểm tra lịch hẹn mới nhất.

            Trân trọng,
            Phòng khám Đa khoa An Nhiên
            """;
        var htmlBody = $"""
            <!doctype html>
            <html lang="vi">
            <body style="font-family:Arial,sans-serif;color:#173e65">
              <h2>Phòng khám Đa khoa An Nhiên</h2>
              <p>Xin chào {System.Net.WebUtility.HtmlEncode(recipientName)},</p>
              <p>{System.Net.WebUtility.HtmlEncode(message)
                  .Replace("\r\n", "<br>")
                  .Replace("\n", "<br>")}</p>
              <p>Vui lòng đăng nhập Cổng bệnh nhân để kiểm tra lịch hẹn mới nhất.</p>
            </body>
            </html>
            """;

        await SendEmailAsync(
            recipientEmail,
            subject,
            textBody,
            htmlBody,
            ct);
    }

    // =====================================================
    // SHARED SMTP SERVICE
    // =====================================================

    private async Task SendEmailAsync(
        string recipientEmail,
        string subject,
        string textBody,
        string htmlBody,
        CancellationToken ct)
    {
        ValidateSettings();

        // ==================== VALIDATE RECIPIENT ====================

        if (string.IsNullOrWhiteSpace(recipientEmail) ||
            !MailboxAddress.TryParse(
                recipientEmail,
                out var recipient))
        {
            throw new ArgumentException(
                "Email người nhận không hợp lệ.",
                nameof(recipientEmail));
        }

        // ==================== MIME MESSAGE ====================

        var message = new MimeMessage();

        message.From.Add(
            new MailboxAddress(
                settings.SenderName,
                settings.SenderEmail));

        message.To.Add(recipient);

        message.Subject = subject;

        message.Body = new BodyBuilder
        {
            TextBody = textBody,
            HtmlBody = htmlBody
        }.ToMessageBody();

        // ==================== TIMEOUT ====================

        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(ct);

        timeout.CancelAfter(
            TimeSpan.FromSeconds(settings.TimeoutSeconds));

        var token = timeout.Token;

        // ==================== SMTP CLIENT ====================

        using var client = new SmtpClient
        {
            Timeout = settings.TimeoutSeconds * 1000
        };

        var socketOptions = settings.Port switch
        {
            465 => SecureSocketOptions.SslOnConnect,

            587 => SecureSocketOptions.StartTls,

            _ => throw new InvalidOperationException(
                "Cổng SMTP không được hỗ trợ.")
        };

        await client.ConnectAsync(
            settings.Host,
            settings.Port,
            socketOptions,
            token);

        await client.AuthenticateAsync(
            settings.Username,
            settings.Password,
            token);

        // MailKit 5.

        var request = new SendRequest(message);

        var result = await client.SendAsync(
            request,
            cancellationToken: token);

        if (!result.AcceptedRecipients.Any() ||
            result.RejectedRecipients.Any())
        {
            throw new InvalidOperationException(
                "SMTP Server không chấp nhận Email.");
        }

        try
        {
            await client.DisconnectAsync(
                true,
                token);
        }
        catch
        {
            // Email đã được SMTP chấp nhận.
        }
    }

    // =====================================================
    // OTP HTML TEMPLATE - MATCH IMAGE 1
    // =====================================================

    private static string BuildOtpHtml(
        string title,
        string description,
        string otpCode,
        string recipientName)
    {
        var content = $"""
            <h2 style="margin:0 0 22px;
                       color:#173e65;
                       font-size:23px;
                       line-height:1.4;
                       font-weight:700;">

                {H(title)}

            </h2>

            <p style="margin:0 0 18px;
                      color:#263b50;
                      font-size:14px;
                      line-height:1.8;">

                Xin chào
                <strong style="color:#173e65;">
                    {H(recipientName)}
                </strong>,

            </p>

            <p style="margin:0 0 22px;
                      color:#34495e;
                      font-size:14px;
                      line-height:1.8;">

                {H(description)}

            </p>

            <!-- OTP CARD -->

            <table role="presentation"
                   width="100%"
                   cellspacing="0"
                   cellpadding="0"
                   style="margin:24px 0;
                          background:#edf6fd;
                          border:1px solid #d4e5f6;
                          border-radius:12px;">

                <tr>
                    <td align="center"
                        style="padding:25px 15px;">

                        <div style="font-size:12px;
                                    font-weight:700;
                                    color:#68839c;
                                    letter-spacing:1.8px;">

                            MÃ XÁC MINH

                        </div>

                        <div style="margin:17px 0;
                                    color:#1769aa;
                                    font-size:35px;
                                    font-weight:700;
                                    letter-spacing:9px;
                                    line-height:1.3;">

                            {H(otpCode)}

                        </div>

                        <div style="font-size:12px;
                                    color:#71869b;">

                            Hiệu lực tối đa 5 phút

                        </div>

                    </td>
                </tr>

            </table>

            <!-- SECURITY WARNING -->

            <table role="presentation"
                   width="100%"
                   cellspacing="0"
                   cellpadding="0"
                   style="margin:20px 0;
                          background:#fff9e9;
                          border:1px solid #eadfb8;
                          border-radius:9px;">

                <tr>
                    <td style="padding:14px 15px;
                               color:#8d6c27;
                               font-size:12px;
                               line-height:1.8;">

                        <strong>
                            &#9888; Lưu ý bảo mật:
                        </strong>

                        Không chia sẻ mã xác minh với bất kỳ ai,
                        kể cả nhân viên phòng khám.

                    </td>
                </tr>

            </table>

            <p style="margin:23px 0 0;
                      color:#71869b;
                      font-size:13px;
                      line-height:1.8;">

                Nếu bạn không thực hiện yêu cầu này,
                vui lòng bỏ qua Email.

            </p>
            """;

        return BuildOtpLayout(
            title,
            content);
    }

    // =====================================================
    // OTP EMAIL LAYOUT
    // =====================================================

    private static string BuildOtpLayout(
        string title,
        string content)
    {
        return $"""
            <!DOCTYPE html>
            <html lang="vi">

            <head>
                <meta charset="UTF-8">

                <meta name="viewport"
                      content="width=device-width, initial-scale=1.0">

                <title>{H(title)}</title>
            </head>

            <body style="margin:0;
                         padding:24px 10px;
                         background:#f0f5fa;
                         font-family:Arial,Helvetica,sans-serif;
                         color:#173e65;">

                <table role="presentation"
                       width="100%"
                       cellspacing="0"
                       cellpadding="0">

                    <tr>
                        <td align="center">

                            <table role="presentation"
                                   width="100%"
                                   cellspacing="0"
                                   cellpadding="0"
                                   style="max-width:600px;
                                          background:#ffffff;
                                          border:1px solid #dce6ef;
                                          border-radius:15px;
                                          overflow:hidden;">

                                <!-- HEADER -->

                                <tr>
                                    <td style="padding:22px 25px;
                                               background:#155b8d;
                                               background-image:linear-gradient(115deg,#124a76,#1679a9);
                                               color:#ffffff;">

                                        <table role="presentation"
                                               width="100%"
                                               cellspacing="0"
                                               cellpadding="0">

                                            <tr>

                                                <!-- BRAND -->

                                                <td valign="middle">

                                                    <table role="presentation"
                                                           cellspacing="0"
                                                           cellpadding="0">

                                                        <tr>

                                                            <td width="46"
                                                                height="46"
                                                                align="center"
                                                                valign="middle"
                                                                style="background:#e8f3ff;
                                                                       border-radius:11px;
                                                                       color:#155b8d;
                                                                       font-size:27px;
                                                                       font-weight:bold;">

                                                                &#10010;

                                                            </td>

                                                            <td style="padding-left:12px;">

                                                                <div style="font-size:22px;
                                                                            font-weight:700;
                                                                            color:#ffffff;">

                                                                    An Nhiên

                                                                </div>

                                                                <div style="margin-top:5px;
                                                                            font-size:10px;
                                                                            letter-spacing:2px;
                                                                            color:#d5e9f8;">

                                                                    PHÒNG KHÁM ĐA KHOA

                                                                </div>

                                                            </td>

                                                        </tr>

                                                    </table>

                                                </td>

                                                <!-- SECURITY LABEL -->

                                                <td align="right"
                                                    valign="middle">

                                                    <span style="display:inline-block;
                                                                 padding:9px 12px;
                                                                 border:1px solid rgba(255,255,255,.3);
                                                                 border-radius:20px;
                                                                 background:rgba(255,255,255,.12);
                                                                 color:#ffffff;
                                                                 font-size:10px;
                                                                 font-weight:bold;
                                                                 white-space:nowrap;">

                                                        &#128274;
                                                        XÁC THỰC BẢO MẬT

                                                    </span>

                                                </td>

                                            </tr>

                                        </table>

                                    </td>
                                </tr>

                                <!-- TEAL ACCENT -->

                                <tr>
                                    <td height="4"
                                        style="height:4px;
                                               background:#39b7a8;
                                               font-size:0;
                                               line-height:0;">

                                        &nbsp;

                                    </td>
                                </tr>

                                <!-- MAIN CONTENT -->

                                <tr>
                                    <td style="padding:30px 28px;
                                               font-size:14px;
                                               line-height:1.8;">

                                        {content}

                                        <p style="margin:25px 0 0;
                                                  color:#34495e;
                                                  font-size:14px;">

                                            Trân trọng,

                                            <br>

                                            <strong style="color:#173e65;">
                                                Phòng khám Đa khoa An Nhiên
                                            </strong>

                                        </p>

                                    </td>
                                </tr>

                                <!-- FOOTER -->

                                <tr>
                                    <td style="padding:18px 22px;
                                               background:#f7f9fc;
                                               border-top:1px solid #e0e8f0;
                                               text-align:center;
                                               color:#8494a3;
                                               font-size:11px;
                                               line-height:1.8;">

                                        <strong style="color:#60778c;">

                                            © 2026 Phòng khám Đa khoa An Nhiên

                                        </strong>

                                        <br>

                                        Hotline: 1900 6000

                                        &nbsp;•&nbsp;

                                        120 Phạm Văn Thuận,
                                        Biên Hòa, Đồng Nai

                            

                                    </td>
                                </tr>

                            </table>

                        </td>
                    </tr>

                </table>

            </body>

            </html>
            """;
    }

    // =====================================================
    // FOLLOW-UP HTML TEMPLATE
    // =====================================================

    private static string BuildFollowUpHtml(
        FollowUpReminderEmail reminder,
        string dateLabel,
        string timeLabel,
        string room,
        string? appointmentUrl)
    {
        var button = appointmentUrl is null

            ? """
                <p style="text-align:center;
                          color:#1769aa;">

                    Vui lòng đăng nhập Cổng bệnh nhân
                    để xem chi tiết lịch hẹn.

                </p>
                """

            : $"""
                <table role="presentation"
                       width="100%"
                       cellspacing="0"
                       cellpadding="0"
                       style="margin:26px 0;">

                    <tr>
                        <td align="center">

                            <a href="{H(appointmentUrl)}"
                               style="display:inline-block;
                                      padding:14px 25px;
                                      border-radius:25px;
                                      background:#155589;
                                      color:#ffffff;
                                      text-decoration:none;
                                      font-weight:bold;
                                      font-size:13px;">

                                XEM CHI TIẾT LỊCH HẸN &#8594;

                            </a>

                        </td>
                    </tr>

                </table>
                """;

        var content = $"""
            <h2 style="margin:0 0 20px;
                       color:#173e65;
                       font-size:23px;">

                Nhắc lịch tái khám

            </h2>

            <p>
                <strong>Kính chào Quý khách,</strong>
            </p>

            <p>
                Phòng khám Đa khoa An Nhiên xin nhắc
                Quý khách về lịch tái khám đã được xác nhận
                vào ngày <strong>{H(dateLabel)}</strong>.
            </p>

            <table role="presentation"
                   width="100%"
                   cellspacing="0"
                   cellpadding="0"
                   style="margin:20px 0;
                          background:#f3f7fb;
                          border:1px solid #dce6ef;
                          border-radius:10px;
                          font-size:13px;">

                {DetailRow(
                    "Bác sĩ phụ trách",
                    $"BS. {reminder.DoctorName}")}

                {DetailRow(
                    "Thời gian khám",
                    timeLabel)}

                {DetailRow(
                    "Mã lịch hẹn",
                    $"#{reminder.AppointmentId}")}

                {DetailRow(
                    "Phòng khám",
                    room)}

            </table>

            <div style="padding:16px;
                        background:#fff9e9;
                        border:1px solid #e9dfbd;
                        border-radius:9px;
                        color:#8d6c27;
                        font-size:13px;">

                <strong>LƯU Ý TỪ BÁC SĨ</strong>

                <p style="margin:8px 0 0;">

                    Vui lòng đăng nhập Cổng bệnh nhân
                    để xem lời dặn và hướng dẫn chuẩn bị
                    trước khi tái khám.

                </p>

            </div>

            {button}

            <p style="border-top:1px solid #dce6ef;
                      padding-top:20px;">

                Quý khách vui lòng đến trước giờ khám
                khoảng 15 phút để làm thủ tục tiếp nhận
                tại quầy lễ tân.

            </p>

            <p style="color:#71869b;
                      font-size:13px;">

                Nếu cần đổi lịch, vui lòng liên hệ phòng khám.
                Thông tin mới nhất được cập nhật trên
                Cổng bệnh nhân.

            </p>
            """;

        return BuildLayout(
            "Nhắc lịch tái khám",
            "HỆ THỐNG NHẮC LỊCH TỰ ĐỘNG",
            content);
    }

    // =====================================================
    // EMAIL DETAIL ROW
    // =====================================================

    private static string DetailRow(
        string label,
        string value)
    {
        return $"""
            <tr>

                <td style="padding:12px 15px;
                           width:36%;
                           color:#71869b;
                           vertical-align:top;">

                    {H(label)}

                </td>

                <td style="padding:12px 15px;
                           color:#173e65;
                           font-weight:bold;">

                    {H(value)}

                </td>

            </tr>
            """;
    }

    // =====================================================
    // SHARED EMAIL LAYOUT - FOLLOW-UP
    // =====================================================

    private static string BuildLayout(
        string title,
        string subtitle,
        string content)
    {
        return $"""
            <!DOCTYPE html>
            <html lang="vi">

            <head>

                <meta charset="UTF-8">

                <meta name="viewport"
                      content="width=device-width, initial-scale=1.0">

                <title>{H(title)}</title>

            </head>

            <body style="margin:0;
                         padding:24px 12px;
                         background:#f0f5fa;
                         font-family:Arial,sans-serif;
                         color:#173e65;">

                <table role="presentation"
                       width="100%"
                       cellspacing="0"
                       cellpadding="0">

                    <tr>
                        <td align="center">

                            <table role="presentation"
                                   width="100%"
                                   cellspacing="0"
                                   cellpadding="0"
                                   style="max-width:580px;
                                          background:#ffffff;
                                          border:1px solid #dce6ef;
                                          border-radius:14px;">

                                <tr>
                                    <td style="padding:26px 30px;
                                               background:#143d68;
                                               color:#ffffff;
                                               text-align:center;
                                               border-radius:14px 14px 0 0;">

                                        <div style="font-size:23px;
                                                    font-weight:bold;">

                                            An Nhiên

                                        </div>

                                        <div style="margin-top:6px;
                                                    font-size:11px;
                                                    letter-spacing:2px;
                                                    color:#c5def5;">

                                            PHÒNG KHÁM ĐA KHOA

                                        </div>

                                        <div style="margin-top:12px;
                                                    font-size:10px;
                                                    color:#c5def5;">

                                            {H(subtitle)}

                                        </div>

                                    </td>
                                </tr>

                                <tr>
                                    <td style="padding:30px;
                                               font-size:14px;
                                               line-height:1.8;">

                                        {content}

                                        <p style="margin-top:24px;">

                                            Trân trọng,<br>

                                            <strong>
                                                Phòng khám Đa khoa An Nhiên
                                            </strong>

                                        </p>

                                    </td>
                                </tr>

                                <tr>
                                    <td style="padding:18px 25px;
                                               background:#f7f9fc;
                                               border-top:1px solid #e0e8f0;
                                               text-align:center;
                                               color:#8999a8;
                                               font-size:11px;
                                               line-height:1.7;">

                                        Đây là Email tự động từ hệ thống.

                                        <br>

                                        Vui lòng không trả lời Email này.

                                    </td>
                                </tr>

                            </table>

                        </td>
                    </tr>

                </table>

            </body>

            </html>
            """;
    }

    // =====================================================
    // HTML ENCODING
    // =====================================================

    private static string H(string? value)
    {
        return WebUtility.HtmlEncode(value ?? "");
    }

    // =====================================================
    // APPOINTMENT URL
    // =====================================================

    private static string? ValidateAppointmentUrl(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||

            !Uri.TryCreate(
                value,
                UriKind.Absolute,
                out var uri))
        {
            return null;
        }

        if (uri.Scheme != Uri.UriSchemeHttps &&

            !(uri.Scheme == Uri.UriSchemeHttp &&
              uri.IsLoopback))
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(uri.UserInfo))
            return null;

        return uri.AbsoluteUri;
    }

    // =====================================================
    // SMTP VALIDATION
    // =====================================================

    private void ValidateSettings()
    {
        if (string.IsNullOrWhiteSpace(settings.Host) ||

            string.IsNullOrWhiteSpace(settings.Username) ||

            string.IsNullOrWhiteSpace(settings.Password) ||

            string.IsNullOrWhiteSpace(settings.SenderEmail) ||

            string.IsNullOrWhiteSpace(settings.SenderName))
        {
            throw new InvalidOperationException(
                "Chưa cấu hình đầy đủ Email SMTP.");
        }

        if (!MailboxAddress.TryParse(
                settings.SenderEmail,
                out _))
        {
            throw new InvalidOperationException(
                "SenderEmail không hợp lệ.");
        }

        if (settings.Port is not (465 or 587))
        {
            throw new InvalidOperationException(
                "SMTP phải sử dụng cổng 465 hoặc 587.");
        }

        if (settings.TimeoutSeconds is < 5 or > 60)
        {
            throw new InvalidOperationException(
                "Email TimeoutSeconds phải từ 5 đến 60.");
        }
    }
}