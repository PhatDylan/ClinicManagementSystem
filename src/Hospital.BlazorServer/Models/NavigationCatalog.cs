namespace Hospital.BlazorServer.Models;

public sealed record MenuEntry(
    string Label,
    string Href,
    string Icon
);

public sealed record ActorMenu(
    string Role,
    string Title,
    string Subtitle,
    string Home,
    MenuEntry[] Items
);

public static class NavigationCatalog
{
    public static readonly ActorMenu[] Actors =
    [
        new("Admin", "Quản trị", "Quản lý phòng khám",
            "/admin/dashboard",
        [
            new("Tổng quan", "/admin/dashboard", "▦"),
            new("Người dùng", "/admin/users", "♙"),
            new("Bác sĩ", "/admin/doctors", "✚"),
            new("Quản lý phòng khám", "/admin/clinic-rooms", "⌂"),
            new("Điều phối lịch", "/admin/doctor-schedules", "▣"),
            new("Bệnh nhân", "/admin/patients", "♡"),
            new("Dịch vụ phòng khám", "/admin/services", "▤"),
            new("Gói xét nghiệm", "/admin/lab-packages", "⚗"),
            new("Danh mục thuốc", "/admin/medications", "▤"),
            new("Nhập / xuất kho", "/admin/medication-stock", "◈"),
            new("Báo cáo", "/admin/reports", "▥")
        ]),

        new("Receptionist", "Lễ tân", "Tiếp nhận và thu ngân",
            "/receptionist/dashboard",
        [
            new("Tổng quan", "/receptionist/dashboard", "▦"),
            new("Lịch hẹn", "/receptionist/appointments", "▣"),
            new("Bệnh nhân", "/receptionist/patients", "♡"),

            // ==================== LIVE CHAT ====================

            new("Hỗ trợ trực tuyến", "/receptionist/chat", "▱"),

            // =================================================

            new("Hóa đơn", "/receptionist/invoices", "▤"),
            new("Thu tiền", "/receptionist/payments", "◈")
        ]),

        new("Doctor", "Bác sĩ", "Khám và điều trị",
            "/doctor/dashboard",
        [
            new("Tổng quan", "/doctor/dashboard", "▦"),
            new("Lịch khám", "/doctor/appointments", "▣"),
            new("Hồ sơ khám", "/doctor/medical-records", "▤"),
            new("Xét nghiệm", "/doctor/lab-results", "⚗"),
            new("Kê đơn", "/doctor/prescriptions", "✎")
        ]),

        new("Technician", "Kỹ thuật viên", "Xét nghiệm",
            "/technician/dashboard",
        [
            new("Tổng quan", "/technician/dashboard", "▦"),
            new("Chỉ định", "/technician/service-orders", "▤"),
            new("Kết quả xét nghiệm", "/technician/lab-results", "⚗")
        ]),

        new("Pharmacist", "Dược sĩ", "Quầy thuốc",
            "/pharmacist/dashboard",
        [
            new("Tổng quan", "/pharmacist/dashboard", "▦"),
            new("Đơn chờ cấp", "/pharmacist/prescriptions", "✎"),
            new("Cấp phát thuốc", "/pharmacist/dispensations", "◈"),
            new("Danh mục thuốc", "/pharmacist/inventory", "▤")
        ]),

        new("Patient", "Bệnh nhân", "Hồ sơ cá nhân",
            "/patient/dashboard",
        [
            new("Tổng quan", "/patient/dashboard", "▦"),
            new("Lịch hẹn", "/patient/appointments", "▣"),
            new("Hồ sơ khám", "/patient/medical-records", "▤"),
            new("Kết quả xét nghiệm", "/patient/lab-results", "⚗"),
            new("Đơn thuốc", "/patient/prescriptions", "✎"),
            new("Hóa đơn", "/patient/invoices", "◈")
        ])
    ];

    public static ActorMenu? ByRole(string? role) =>
        Actors.FirstOrDefault(x =>
            string.Equals(
                x.Role,
                role,
                StringComparison.OrdinalIgnoreCase));
}