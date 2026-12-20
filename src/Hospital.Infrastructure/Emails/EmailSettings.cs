namespace Hospital.Infrastructure.Email;

public sealed class EmailSettings
{
    public const string SectionName = "Email";

    // ==================== SMTP SERVER ====================

    public string Host { get; set; } = "smtp.gmail.com";

    public int Port { get; set; } = 587;

    // ==================== AUTHENTICATION ====================

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    // ==================== SENDER ====================

    public string SenderName { get; set; } = "Phòng khám Đa khoa An Nhiên";

    public string SenderEmail { get; set; } = string.Empty;

    // ==================== TIMEOUT ====================

    public int TimeoutSeconds { get; set; } = 20;
}