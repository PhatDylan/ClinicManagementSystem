# Hospital.BlazorServer – Frontend Clinic Management

**Blazor Web App (.NET 10, Interactive Server)**. Cấu trúc kế thừa từ bài học `SalesDb.BlazorServer`:
`Components/Pages`, `Components/Layout`, `Components/Shared`, `Models`, `Services`, `wwwroot`.

## Bắt đầu

1. Copy cả thư mục `Hospital.BlazorServer` vào `ClinicManagementSystem/src/`.
2. Chạy `dotnet sln add src/Hospital.BlazorServer/Hospital.BlazorServer.csproj` tại gốc solution (hỗ trợ .sln và .slnx trên .NET 10).
3. Chạy Backend: `dotnet run --project src/Hospital.Api`.
4. Xem địa chỉ API thật trong output `Now listening on` của Backend; sửa `ApiBaseUrl` trong `src/Hospital.BlazorServer/appsettings.json` thành **đúng địa chỉ kèm dấu / cuối**. Mặc định placeholder: `https://localhost:7001/`.
5. Chạy Frontend: `dotnet run --project src/Hospital.BlazorServer` → `http://localhost:5191`.
6. Login username/password từ Module 1; dữ liệu và quyền được backend xác nhận.

## Trang được tách theo actor

- `Components/Pages/Admin` – Dashboard (API thật), Users, Doctors, Patients, Medications, Reports.
- `Components/Pages/Receptionist` – Dashboard, Appointments, Patients, Invoices, Payments.
- `Components/Pages/Doctor` – Dashboard, Appointments, MedicalRecords, LabResults, Prescriptions.
- `Components/Pages/Technician` – Dashboard, ServiceOrders, LabResults.
- `Components/Pages/Pharmacist` – Dashboard, Prescriptions, Dispensations, Inventory.
- `Components/Pages/Patient` – Dashboard, Appointments, MedicalRecords, Prescriptions, Invoices.

Menu tự lọc theo role của tài khoản (khi có nhiều role, ưu tiên role đầu tiên theo thứ tự trong NavigationCatalog). Trang có `[Authorize(Roles = "...")]` riêng; Backend vẫn kiểm tra JWT, quyền, ownership.

## Đã hoạt động / cần nối thêm

- **Đã viết:** Sidebar màu xanh dương, responsive dashboard, login cookie + JWT API, phân role, dashboard Admin từ `/api/reports/dashboard`, bảng dữ liệu chung kết nối HTTP, form JSON dành cho tích hợp POST/PATCH.
- **Bắt buộc đối chiếu:** JSON thực tế của `POST /api/auth/login` và `/api/auth/me`. Đã hỗ trợ nhiều cách đặt tên `token`, `accessToken`, `roles`, nhưng nếu Backend trả envelope khác cần điều chỉnh `Services/AuthApiClient.cs`.
- **Các GET không chắc trùng route Backend:** `api/users`, `api/appointments/me`, `api/service-orders`, `api/lab-results`, `api/medical-records/me`, `api/invoices/appointment/1` là đường dẫn gợi ý; mở Swagger và sửa `Endpoint` trong file `.razor` tương ứng. API trả 404/403 được hiển thị rõ thay vì giả dữ liệu.
- **Form thao tác:** `QuickActionPanel` là màn hình MVP tích hợp HTTP để thử API, chưa phải form nghiệp vụ hoàn chỉnh. Kiểm tra kỹ ID và JSON trước khi gửi.
- **Chưa triển khai:** bảng có phân trang / modal chỉnh sửa, các biểu mẫu nghiệp vụ chi tiết, xử lý refresh token, server-side storage/session cho access token, quản lý role động, toast, export và audit. Những phần này sẽ phát triển theo từng module trong các lần trao đổi tiếp theo.

## Bảo mật

Cookie auth được ký/mã hóa bằng ASP.NET Core Data Protection, HttpOnly, SameSite Lax, có antiforgery khi đăng nhập/đăng xuất. JWT của Backend hiện lưu trong **authentication ticket của cookie** để các Razor component server-side gọi API; không có localStorage hay JS đọc token. Với production nên lưu token server-side qua session/ticket store hoặc vault; cần HTTPS bắt buộc, cấu hình bảo vệ keys Data Protection và thời hạn token theo Backend. **Không sử dụng bản starter để xử lý thông tin y tế thật trước khi hoàn thiện bảo mật và kiểm thử.**

## Hướng dẫn map endpoint

Các trang render `<ApiDataPanel Endpoint="..."/>`, hãy đổi endpoint dựa theo Swagger hiện tại. Component tự unwrap `ApiResponse<T>` có `success`/`data`, nếu trả 401/403/404 sẽ hiển thị lỗi ngay. Dashboard chỉ hiển thị số liệu thật trả về từ API, không có số demo giả.
