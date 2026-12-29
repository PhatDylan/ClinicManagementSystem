using System.Security.Claims;
using Hospital.Api.Hubs;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Api.Filters;

public sealed class ClinicChangeNotificationFilter(IHubContext<ClinicRealtimeHub> hub, HospitalDbContext db, ILogger<ClinicChangeNotificationFilter> logger) : IAsyncActionFilter
{
    // =====================================================
    // ROLE GROUPS
    // =====================================================

    private const string Admin =
        ClinicRealtimeHub.AdminsGroup;

    private const string Receptionist =
        ClinicRealtimeHub.ReceptionistsGroup;

    private const string Doctor =
        ClinicRealtimeHub.DoctorsGroup;

    private const string Technician =
        ClinicRealtimeHub.TechniciansGroup;

    private const string Pharmacist =
        ClinicRealtimeHub.PharmacistsGroup;

    private const string Patient =
        ClinicRealtimeHub.PatientsGroup;

    // =====================================================
    // EXECUTE ACTION
    // =====================================================

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var executed = await next();

        if (executed.Exception is not null ||
            executed.Canceled)
        {
            return;
        }

        var request = context.HttpContext.Request;

        if (!IsMutation(request.Method) ||
            !IsSuccessfulResponse(executed))
        {
            return;
        }

        var statusCode = executed.Result switch
        {
            ObjectResult obj =>
                obj.StatusCode ?? 200,

            StatusCodeResult result =>
                result.StatusCode,

            _ => context.HttpContext.Response.StatusCode
        };

        if (statusCode < 200 || statusCode >= 300)
            return;

        var path = request.Path.Value ?? "";

        var parts = path.Split(
            '/',
            StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 2 ||
            !parts[0].Equals(
                "api",
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        // LabRequests và Lab-Requests đều nhận diện được.

        var controller = parts[1]
            .Replace("-", "")
            .ToLowerInvariant();

        var action = parts[^1].ToLowerInvariant();

        var sessionKey = NormalizeSessionKey(
            request.Headers["X-Session-Key"].ToString());

        var data = GetResponseData(executed);

        var routeId = GetRouteId(context, "id")
            ?? GetFirstIdFromPath(parts);

        var responseId = GetId(data, "Id");

        var notifications =
            new Dictionary<string, HashSet<string>>(
                StringComparer.Ordinal);

        void Add(string eventName, IEnumerable<string> groups)
        {
            if (!notifications.TryGetValue(
                eventName, out var existing))
            {
                existing = Groups();

                notifications[eventName] = existing;
            }

            existing.UnionWith(groups);
        }

        try
        {
            switch (controller)
            {
                // =========================================
                // AUTH / USER MANAGEMENT
                // =========================================

                case "auth":
                    {
                        // Không phát realtime khi đăng nhập.

                        if (action == "signin")
                            break;

                        if (action == "patientsignup" ||
                            action == "patient-signup")
                        {
                            Add("UsersChanged", Groups(Admin));

                            Add("PatientsChanged",
                                Groups(Admin, Receptionist));

                            break;
                        }

                        if (parts.Length == 2 &&
                            HttpMethods.IsPost(request.Method))
                        {
                            Add("UsersChanged", Groups(Admin));

                            // Có thể vừa tạo tài khoản bác sĩ,
                            // cần cập nhật danh sách bác sĩ.

                            Add("AppointmentsChanged",
                                Groups(Admin, Receptionist));

                            break;
                        }

                        if (action is "role" or "status")
                        {
                            Add("UsersChanged", Groups(Admin));

                            Add("AppointmentsChanged",
                                Groups(Admin, Receptionist));
                        }

                        break;
                    }
                    
                case "user":
                case "users":
                case "adminusers":
                    {
                        Add("UsersChanged", Groups(Admin));

                        Add("DoctorsChanged", Groups(Admin, Receptionist));

                        Add("AppointmentsChanged", Groups(Admin, Receptionist));

                        break;
                    }

                // =========================================
                // PATIENTS
                // =========================================

                case "patients":
                    {
                        var groups = Groups(
                            Admin, Receptionist);

                        if (parts.Contains(
                            "me",
                            StringComparer.OrdinalIgnoreCase))
                        {
                            AddCurrentUser(context, groups);
                        }
                        else
                        {
                            var patientId = responseId ?? routeId;

                            if (patientId is > 0)
                            {
                                var userId = await LookupAsync(() =>
                                    db.Patients
                                        .AsNoTracking()
                                        .Where(p =>
                                            p.Id == patientId.Value)
                                        .Select(p => (int?)p.UserId)
                                        .FirstOrDefaultAsync());

                                AddUser(groups, userId);
                            }
                        }

                        Add("PatientsChanged", groups);

                        Add("UsersChanged", Groups(Admin));

                        break;
                    }
                // =========================================
                // DOCTORS
                // =========================================
                case "doctors":
                    {
                        Add("UsersChanged", Groups(Admin));

                        Add("DoctorsChanged", Groups(Admin, Receptionist));

                        Add("AppointmentsChanged",
                            Groups(Admin, Receptionist, Doctor));

                        break;
                    }

                // =========================================
                // CONSULTATION ROOMS / DOCTOR SCHEDULES
                // =========================================

                case "clinicrooms":
                case "consultationrooms":
                case "doctorschedules":
                    {
                        Add(
                            "AppointmentsChanged",
                            Groups(
                                Admin,
                                Receptionist,
                                Doctor,
                                Patient));

                        break;
                    }

                // =========================================
                // APPOINTMENTS
                // =========================================

                case "appointments":
                    {
                        var groups = Groups(
                            Admin, Receptionist);

                        // Ưu tiên AppointmentId thực tế trong
                        // route hoặc DTO trước Response.Id.

                        var appointmentId =
                            GetRouteId(context, "appointmentId")

                            ?? GetId(data, "AppointmentId")

                            ?? GetArgumentId(
                                context, "AppointmentId")

                            ?? routeId

                            ?? responseId;

                        await AddAppointmentOwnersAsync(
                            appointmentId,
                            groups,
                            includePatient: true);

                        // Bác sĩ cũ cũng cần làm mới danh sách
                        // nếu lịch hẹn được chuyển sang bác sĩ khác.

                        groups.Add(Doctor);

                        if (action == "missed")
                        {
                            groups.Add(Patient);
                        }

                        Add("AppointmentsChanged", groups);

                        if (action == "complete")
                        {
                            var prescriptionGroups = Groups(
                                Pharmacist);

                            await AddAppointmentOwnersAsync(
                                appointmentId,
                                prescriptionGroups,
                                includePatient: true);

                            Add("PrescriptionsChanged",
                                prescriptionGroups);

                            Add("InvoicesChanged",
                                Groups(Admin, Receptionist));

                            Add("LabResultsChanged",
                                prescriptionGroups);
                        }

                        break;
                    }

                // =========================================
                // MEDICAL RECORDS
                // =========================================

                case "medicalrecords":
                    {
                        var recordId = responseId ?? routeId;

                        var isComplete = action == "complete";

                        var groups = Groups(
                            Admin, Receptionist);

                        AddCurrentUser(context, groups);

                        await AddMedicalRecordOwnersAsync(
                            recordId,
                            groups,
                            includePatient: isComplete);

                        Add("AppointmentsChanged", groups);

                        if (isComplete)
                        {
                            var target = Groups(Pharmacist);

                            await AddMedicalRecordOwnersAsync(
                                recordId,
                                target,
                                includePatient: true);

                            Add("PrescriptionsChanged", target);

                            Add("LabResultsChanged", target);

                            Add("InvoicesChanged",
                                Groups(Admin, Receptionist));
                        }

                        break;
                    }

                // =========================================
                // LAB PACKAGES
                // =========================================

                case "labpackages":
                    {
                        Add("LabRequestsChanged",
                            Groups(Admin, Doctor, Technician));

                        break;
                    }

                // =========================================
                // LAB REQUESTS
                // =========================================

                case "labrequests":
                    {
                        var groups = Groups(Admin, Technician);

                        var recordId =
                            GetArgumentId(
                                context, "MedicalRecordId")

                            ?? GetId(data, "MedicalRecordId");

                        var requestId = responseId ?? routeId;

                        if (recordId is null &&
                            requestId is > 0)
                        {
                            recordId = await LookupAsync(() =>
                                db.LabRequests
                                    .AsNoTracking()
                                    .Where(x =>
                                        x.Id == requestId.Value)
                                    .Select(x =>
                                        (int?)x.MedicalRecordId)
                                    .FirstOrDefaultAsync());
                        }

                        await AddMedicalRecordOwnersAsync(
                            recordId,
                            groups,
                            includePatient: false);

                        AddCurrentUser(context, groups);

                        Add("LabRequestsChanged", groups);

                        break;
                    }

                // =========================================
                // SERVICE ORDERS
                // =========================================

                case "serviceorders":
                    {
                        var groups = Groups(Admin, Technician);

                        var recordId =
                            GetArgumentId(
                                context, "MedicalRecordId")

                            ?? GetId(data, "MedicalRecordId");

                        var orderId = responseId ?? routeId;

                        if (recordId is null &&
                            orderId is > 0)
                        {
                            recordId = await LookupAsync(() =>
                                db.ServiceOrders
                                    .AsNoTracking()
                                    .Where(x =>
                                        x.Id == orderId.Value)
                                    .Select(x =>
                                        (int?)x.MedicalRecordId)
                                    .FirstOrDefaultAsync());
                        }

                        await AddMedicalRecordOwnersAsync(
                            recordId,
                            groups,
                            includePatient: false);

                        AddCurrentUser(context, groups);

                        Add("LabRequestsChanged", groups);

                        break;
                    }

                // =========================================
                // LAB RESULTS
                // =========================================

                case "labresults":
                    {
                        var groups = Groups(Technician);

                        var recordId =
                            GetId(data, "MedicalRecordId")

                            ?? GetArgumentId(
                                context, "MedicalRecordId");

                        var resultId =
                            GetRouteId(context, "labResultId")

                            ?? routeId

                            ?? responseId;

                        if (recordId is null &&
                            resultId is > 0)
                        {
                            recordId = await LookupAsync(() =>
                                db.LabResults
                                    .AsNoTracking()
                                    .Where(x =>
                                        x.Id == resultId.Value)
                                    .Select(x =>
                                        (int?)x.ServiceOrder
                                            .MedicalRecordId)
                                    .FirstOrDefaultAsync());
                        }

                        if (recordId is null)
                        {
                            var orderId =
                                GetArgumentId(
                                    context, "ServiceOrderId")

                                ?? GetId(data, "ServiceOrderId");

                            if (orderId is > 0)
                            {
                                recordId = await LookupAsync(() =>
                                    db.ServiceOrders
                                        .AsNoTracking()
                                        .Where(x =>
                                            x.Id == orderId.Value)
                                        .Select(x =>
                                            (int?)x.MedicalRecordId)
                                        .FirstOrDefaultAsync());
                            }
                        }

                        await AddMedicalRecordOwnersAsync(
                            recordId,
                            groups,
                            includePatient: false);



                        Add("LabResultsChanged", groups);

                        Add("LabRequestsChanged", groups);

                        break;
                    }

                // =========================================
                // PRESCRIPTIONS
                // =========================================

                case "prescriptions":
                    {
                        var groups = Groups();

                        var recordId =
                            GetArgumentId(
                                context, "MedicalRecordId")

                            ?? GetId(data, "MedicalRecordId");

                        var prescriptionId =
                            GetRouteId(
                                context, "prescriptionId")

                            ?? routeId

                            ?? responseId;

                        if (recordId is null)
                        {
                            recordId = await GetRecordIdAsync(
                                prescriptionId);
                        }

                        await AddMedicalRecordOwnersAsync(
                            recordId,
                            groups,
                            includePatient: false);

                        AddCurrentUser(context, groups);

                        if (action is "confirm" or "cancel")
                        {
                            groups.Add(Pharmacist);

                            groups.Add(Admin);

                            var stockGroups = Groups(
                                Admin, Pharmacist, Doctor);

                            Add("StockChanged", stockGroups);

                            Add("MedicationsChanged", stockGroups);
                        }

                        Add("PrescriptionsChanged", groups);

                        break;
                    }

                // =========================================
                // MEDICATION DISPENSATIONS
                // =========================================

                case "medicationdispensations":
                    {
                        // Lưu phiếu soạn chỉ thay đổi
                        // dữ liệu chuẩn bị cấp phát.
                        // Chưa trừ kho và chưa lập hóa đơn.

                        if (action == "preparation")
                        {
                            Add("PrescriptionsChanged",
                                Groups(Pharmacist));

                            break;
                        }

                        var prescriptionId =
                            GetRouteId(
                                context, "prescriptionId")

                            ?? GetArgumentId(
                                context, "PrescriptionId")

                            ?? GetId(data, "PrescriptionId")

                            ?? routeId;

                        var recordId = await GetRecordIdAsync(
                            prescriptionId);

                        var groups = Groups(
                            Admin, Pharmacist);

                        await AddMedicalRecordOwnersAsync(
                            recordId,
                            groups,
                            includePatient: true);

                        Add("PrescriptionsChanged", groups);

                        var stockGroups = Groups(
                            Admin, Pharmacist, Doctor);

                        Add("StockChanged", stockGroups);

                        Add("MedicationsChanged", stockGroups);

                        // NEW:
                        // Hoàn tất cấp phát thuốc có thể làm
                        // lịch khám đủ điều kiện lập hóa đơn.

                        Add("InvoicesChanged",
                            Groups(Admin, Receptionist));

                        break;
                    }

                // =========================================
                // MEDICATION CATALOG / STOCK
                // =========================================

                case "medications":
                    {
                        Add("MedicationsChanged",
                            Groups(Admin, Pharmacist, Doctor));

                        break;
                    }

                case "medicationstock":
                case "medicationstocks":
                    {
                        var groups = Groups(
                            Admin, Pharmacist, Doctor);

                        Add("StockChanged", groups);

                        Add("MedicationsChanged", groups);

                        break;
                    }

                // =========================================
                // PAYMENTS
                // =========================================

                case "payments":
                    {
                        var groups = Groups(
                            Admin, Receptionist);

                        // PayCashDto.InvoiceId.

                        var invoiceId =
                            GetArgumentId(context, "InvoiceId")

                            ?? GetRouteId(context, "invoiceId")

                            ?? GetId(data, "InvoiceId")

                            ?? GetId(
                                GetProperty(data, "Invoice"),
                                "Id")

                            ?? routeId;

                        // NEW:
                        // Chỉ thông báo Patient sở hữu hóa đơn.

                        await AddInvoicePatientAsync(
                            invoiceId, groups);

                        Add("PaymentsChanged", groups);

                        Add("InvoicesChanged", groups);

                        break;
                    }

                // =========================================
                // INVOICES
                // =========================================

                case "invoices":
                    {
                        var groups = Groups(
                            Admin, Receptionist);

                        var invoiceId = responseId ?? routeId;

                        await AddInvoicePatientAsync(
                            invoiceId, groups);

                        Add("InvoicesChanged", groups);

                        break;
                    }

                // =========================================
                // SERVICES
                // =========================================

                case "services":
                    {
                        Add("ServicesChanged",
                            Groups(
                                Admin,
                                Receptionist,
                                Doctor,
                                Technician,
                                Patient));

                        break;
                    }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Không thể xác định thông báo realtime cho {Path}.",
                path);
        }

        // =================================================
        // SEND SIGNALR EVENTS
        // =================================================

        foreach (var notification in notifications)
        {
            if (notification.Value.Count == 0)
                continue;

            try
            {
                await hub.Clients
                    .Groups(notification.Value.ToArray())
                    .SendAsync(
                        notification.Key,
                        sessionKey);

                logger.LogInformation(
                    "Realtime SEND: {EventName} | " +
                    "Controller: {Controller} | Groups: {Count}",
                    notification.Key,
                    controller,
                    notification.Value.Count);
            }
            catch (Exception ex)
            {
                // Không báo nghiệp vụ thất bại
                // chỉ vì không gửi được SignalR.

                logger.LogWarning(
                    ex,
                    "Không gửi được sự kiện {EventName}.",
                    notification.Key);
            }
        }
    }

    // =====================================================
    // APPOINTMENT OWNERS
    // =====================================================

    private async Task AddAppointmentOwnersAsync(
        int? appointmentId,
        HashSet<string> groups,
        bool includePatient)
    {
        if (appointmentId is not > 0)
        {
            groups.Add(Doctor);
            return;
        }

        try
        {
            var target = await db.Appointments
                .AsNoTracking()
                .Where(a => a.Id == appointmentId.Value)
                .Select(a => new
                {
                    PatientUserId =
                        a.Patient.UserId,

                    DoctorUserId =
                        a.Doctor.UserId
                })
                .FirstOrDefaultAsync();

            if (target is null)
            {
                groups.Add(Doctor);
                return;
            }

            if (target.DoctorUserId is > 0)
            {
                AddUser(groups, target.DoctorUserId);
            }
            else
            {
                groups.Add(Doctor);
            }

            if (includePatient)
            {
                AddUser(groups, target.PatientUserId);
            }
        }
        catch (Exception ex)
        {
            groups.Add(Doctor);

            logger.LogWarning(
                ex,
                "Không xác định được người sở hữu lịch khám.");
        }
    }

    // =====================================================
    // MEDICAL RECORD OWNERS
    // =====================================================

    private async Task AddMedicalRecordOwnersAsync(
        int? recordId,
        HashSet<string> groups,
        bool includePatient)
    {
        if (recordId is not > 0)
        {
            groups.Add(Doctor);
            return;
        }

        try
        {
            var target = await db.MedicalRecords
                .AsNoTracking()
                .Where(r => r.Id == recordId.Value)
                .Select(r => new
                {
                    PatientUserId =
                        r.Appointment.Patient.UserId,

                    DoctorUserId =
                        r.Appointment.Doctor.UserId,

                    RecordStatus =
                        r.Status,

                    AppointmentStatus =
                        r.Appointment.Status
                })
                .FirstOrDefaultAsync();

            if (target is null)
            {
                groups.Add(Doctor);
                return;
            }

            if (target.DoctorUserId is > 0)
            {
                AddUser(groups, target.DoctorUserId);
            }
            else
            {
                groups.Add(Doctor);
            }

            if (includePatient &&
                target.RecordStatus ==
                    MedicalRecordStatus.Completed &&
                target.AppointmentStatus ==
                    AppointmentStatus.Completed)
            {
                AddUser(groups, target.PatientUserId);
            }
        }
        catch (Exception ex)
        {
            groups.Add(Doctor);

            logger.LogWarning(
                ex,
                "Không xác định được người sở hữu hồ sơ khám.");
        }
    }

    // =====================================================
    // FIND RECORD FROM PRESCRIPTION
    // =====================================================

    private async Task<int?> GetRecordIdAsync(
        int? prescriptionId)
    {
        if (prescriptionId is not > 0)
            return null;

        return await LookupAsync(() =>
            db.Prescriptions
                .AsNoTracking()
                .Where(p => p.Id == prescriptionId.Value)
                .Select(p => (int?)p.MedicalRecordId)
                .FirstOrDefaultAsync());
    }

    // =====================================================
    // FIND PATIENT FROM INVOICE
    // =====================================================

    private async Task AddInvoicePatientAsync(
        int? invoiceId,
        HashSet<string> groups)
    {
        if (invoiceId is not > 0)
            return;

        var patientUserId = await LookupAsync(() =>
            (
                from invoice in db.Set<Invoice>()
                    .AsNoTracking()

                join appointment in db.Appointments
                    .AsNoTracking()

                    on invoice.AppointmentId
                    equals appointment.Id

                where invoice.Id == invoiceId.Value

                select (int?)appointment.Patient.UserId
            )
            .FirstOrDefaultAsync());

        AddUser(groups, patientUserId);
    }

    // =====================================================
    // SAFE DATABASE LOOKUP
    // =====================================================

    private async Task<int?> LookupAsync(
        Func<Task<int?>> query)
    {
        try
        {
            return await query();
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Không thể tra cứu đối tượng nhận realtime.");

            return null;
        }
    }

    // =====================================================
    // GROUP HELPERS
    // =====================================================

    private static HashSet<string> Groups(
        params string[] names)
    {
        return new HashSet<string>(
            names,
            StringComparer.Ordinal);
    }

    private static void AddUser(
        HashSet<string> groups,
        int? userId)
    {
        if (userId is > 0)
        {
            groups.Add(
                ClinicRealtimeHub.UserGroup(userId.Value));
        }
    }

    private static void AddCurrentUser(
        ActionExecutingContext context,
        HashSet<string> groups)
    {
        var value = context.HttpContext.User
            .FindFirstValue(ClaimTypes.NameIdentifier);

        if (int.TryParse(value, out var id))
        {
            AddUser(groups, id);
        }
    }

    // =====================================================
    // REQUEST HELPERS
    // =====================================================

    private static bool IsMutation(string method)
    {
        return HttpMethods.IsPost(method)
            || HttpMethods.IsPut(method)
            || HttpMethods.IsPatch(method)
            || HttpMethods.IsDelete(method);
    }

    private static int? GetRouteId(
        ActionExecutingContext context,
        string name)
    {
        return context.RouteData.Values
            .TryGetValue(name, out var value)

            && int.TryParse(value?.ToString(), out var id)
            && id > 0

                ? id

                : null;
    }

    private static int? GetFirstIdFromPath(
        string[] parts)
    {
        foreach (var part in parts)
        {
            if (int.TryParse(part, out var id) &&
                id > 0)
            {
                return id;
            }
        }

        return null;
    }

    private static int? GetArgumentId(
        ActionExecutingContext context,
        string name)
    {
        foreach (var argument in context.ActionArguments)
        {
            if (argument.Key.Equals(
                    name,
                    StringComparison.OrdinalIgnoreCase)

                && argument.Value is int directId
                && directId > 0)
            {
                return directId;
            }

            var id = GetId(argument.Value, name);

            if (id is > 0)
                return id;
        }

        return null;
    }

    // =====================================================
    // RESPONSE HELPERS
    // =====================================================

    private static object? GetProperty(
        object? value,
        string name)
    {
        return value?.GetType()
            .GetProperty(name)?
            .GetValue(value);
    }

    private static int? GetId(
        object? value,
        string name)
    {
        return GetProperty(value, name) is int id &&
               id > 0

            ? id

            : null;
    }

    private static object? GetResponseData(
        ActionExecutedContext executed)
    {
        if (executed.Result is not ObjectResult result)
            return null;

        return GetProperty(result.Value, "Data")
            ?? result.Value;
    }

    private static bool IsSuccessfulResponse(
        ActionExecutedContext executed)
    {
        if (executed.Result is not ObjectResult result)
            return true;

        return GetProperty(result.Value, "Success")
            is not false;
    }

    private static string NormalizeSessionKey(
        string? value)
    {
        return Guid.TryParse(value, out var guid)
            && guid != Guid.Empty

                ? guid.ToString("N")

                : "";
    }
}