using System.Globalization;
using System.Text.Json;
using Hospital.BlazorServer.Services;

namespace Hospital.BlazorServer.Models;

public sealed class AppointmentWorkflowRow
{
    public int Id { get; set; }

    public int PatientId { get; set; }

    public string PatientName { get; set; } = "";

    public int DoctorId { get; set; }

    public string DoctorName { get; set; } = "";

    public string DoctorSpecialty { get; set; } = "";

    public DateTimeOffset AppointmentDate { get; set; }

    public DateTimeOffset? CheckedInAt { get; set; }

    public DateOnly? FollowUpProposedDate { get; set; }

    public int DurationMinutes { get; set; }

    public string Status { get; set; } = "";

    public string Source { get; set; } = "";

    public string? Notes { get; set; }

    public int? MedicalRecordId { get; set; }

    public int? PreviousMedicalRecordId { get; set; }

    // ==================== ROOM SNAPSHOT ====================

    public int? DoctorScheduleId { get; set; }

    public int? ConsultationRoomId { get; set; }

    public string? ClinicRoomSnapshot { get; set; }

    // ==================== REGISTERED SERVICES ====================

    public List<WorkflowServiceRow> RegisteredServices { get; set; } = [];

    // ==================== COMPUTED PROPERTIES ====================

    public bool IsFollowUp =>
        PreviousMedicalRecordId.HasValue;

    public bool IsPendingFollowUp =>
        Status == "pendingfollowup";

    public bool HasRoom =>
        !string.IsNullOrWhiteSpace(ClinicRoomSnapshot);

    public DateTime LocalDate =>
        AppointmentDate
            .ToOffset(ClinicRoomUi.VietnamOffset)
            .Date;

    public static DateTime Today =>
        DateTimeOffset.UtcNow
            .ToOffset(ClinicRoomUi.VietnamOffset)
            .Date;

    public bool IsToday =>
        AppointmentDate != default &&
        !IsPendingFollowUp &&
        LocalDate == Today;

    public bool CanCheckIn =>
        IsToday && Status == "booked";

    public bool CanStart =>
        IsToday && Status == "waiting";

    public string RoomText =>
        IsPendingFollowUp
            ? "Chưa xác nhận phòng"
            : ClinicRoomUi.DisplaySnapshot(ClinicRoomSnapshot);

    public string DisplayPatientName =>
        string.IsNullOrWhiteSpace(PatientName)
            ? $"Bệnh nhân #{PatientId}"
            : PatientName;

    public string DisplayDoctorName =>
        string.IsNullOrWhiteSpace(DoctorName)
            ? $"Bác sĩ #{DoctorId}"
            : DoctorName;

    public string TimeText =>
        AppointmentDate == default
            ? "—"
            : AppointmentDate
                .ToOffset(ClinicRoomUi.VietnamOffset)
                .ToString("HH:mm");

    public string DateText =>
        IsPendingFollowUp

            ? FollowUpProposedDate.HasValue

                ? $"{FollowUpProposedDate:dd/MM/yyyy} · Chưa chốt giờ"

                : "Chưa xác nhận ngày khám"

            : AppointmentDate == default

                ? "—"

                : ClinicRoomUi.FormatDate(AppointmentDate);

    public string StatusText => Status switch
    {
        "booked" => "Đã đặt",

        "waiting" => "Đang chờ khám",

        "inprogress" => "Đang khám",

        "completed" => "Hoàn thành",

        "cancelled" => "Đã hủy",

        "pendingfollowup" => "Chờ xác nhận tái khám",

        "missed" => "Bỏ hẹn",

        _ => "Chưa xác định"
    };

    public string StatusCss =>
        $"wf-status wf-{Status}";

    public string SourceText =>
        IsFollowUp

            ? "Tái khám"

            : Source.Trim().ToLowerInvariant() switch
            {
                "1" or "online" => "Online",

                "2" or "atcounter" => "Tại quầy",

                "3" or "followup" => "Tái khám",

                _ => "Chưa xác định"
            };

    public string ServiceDescription =>
        RegisteredServices.Count switch
        {
            0 => "Khám theo lịch hẹn",

            1 => RegisteredServices[0].Name,

            _ => $"{RegisteredServices[0].Name} " +
                 $"(+{RegisteredServices.Count - 1} dịch vụ)"
        };

    // ==================== JSON MAPPING ====================

    public static AppointmentWorkflowRow FromJson(JsonElement json)
    {
        var appointmentDate =
            ReadDate(json, "appointmentDate") ?? default;

        var status = ClinicRecordUi.AppointmentState(json);

        if (appointmentDate == default &&
            status != "pendingfollowup")
        {
            throw new InvalidOperationException(
                "Ngày giờ lịch hẹn từ API không hợp lệ.");
        }

        return new AppointmentWorkflowRow
        {
            Id = ReadInt(json, "id", "appointmentId"),

            PatientId = ReadInt(json, "patientId"),

            PatientName = ReadString(json, "patientName"),

            DoctorId = ReadInt(json, "doctorId"),

            DoctorName = ReadString(json, "doctorName"),

            DoctorSpecialty = ReadString(json, "doctorSpecialty"),

            AppointmentDate = appointmentDate,

            CheckedInAt = ReadDate(json, "checkedInAt"),

            FollowUpProposedDate =
                DateOnly.TryParseExact(
                    ReadString(json, "followUpProposedDate"),
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var proposed)
                        ? proposed
                        : null,

            DurationMinutes = ReadInt(json, "durationMinutes"),

            Status = status,

            Source = ReadString(json, "source"),

            Notes = ClinicRoomUi.Clean(
                ReadString(json, "notes")),

            MedicalRecordId =
                ReadNullableInt(json, "medicalRecordId"),

            PreviousMedicalRecordId =
                ReadNullableInt(json, "previousMedicalRecordId"),

            DoctorScheduleId =
                ReadNullableInt(json, "doctorScheduleId"),

            ConsultationRoomId =
                ReadNullableInt(json, "consultationRoomId"),

            // Không lấy Doctor.ClinicRoom.
            // Không tự tạo Snapshot cho lịch cũ.

            ClinicRoomSnapshot = ClinicRoomUi.Clean(
                ReadString(json, "clinicRoomSnapshot")),

            RegisteredServices = ReadServices(json)
        };
    }

    public static List<AppointmentWorkflowRow> FromList(
        JsonElement json)
    {
        var array = FindArray(json);

        if (array.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException(
                "API không trả danh sách lịch hẹn hợp lệ.");
        }

        return array.EnumerateArray()
            .Select(FromJson)
            .Where(x => x.Id > 0)
            .ToList();
    }

    private static List<WorkflowServiceRow> ReadServices(
        JsonElement json)
    {
        var services = Property(json, "registeredServices");

        if (services.ValueKind != JsonValueKind.Array)
            return [];

        return services.EnumerateArray()
            .Select(x => new WorkflowServiceRow
            {
                Id = ReadInt(x, "id"),

                ServiceId = ReadInt(x, "serviceId"),

                Name = ReadString(x, "serviceName", "name"),

                Price = decimal.TryParse(
                    ReadString(x, "referencePrice", "price"),
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out var price)
                        ? price
                        : null
            })
            .ToList();
    }

    // ==================== JSON HELPERS ====================

    public static JsonElement Property(
        JsonElement json,
        string name)
    {
        if (json.ValueKind != JsonValueKind.Object)
            return default;

        foreach (var item in json.EnumerateObject())
        {
            if (item.Name.Equals(
                name,
                StringComparison.OrdinalIgnoreCase))
            {
                return item.Value;
            }
        }

        return default;
    }

    public static JsonElement FindArray(JsonElement json)
    {
        if (json.ValueKind == JsonValueKind.Array)
            return json;

        if (json.ValueKind != JsonValueKind.Object)
            return default;

        foreach (var key in new[]
        {
            "data",
            "items",
            "records",
            "results",
            "appointments",
            "patients",
            "doctors"
        })
        {
            var found = FindArray(Property(json, key));

            if (found.ValueKind == JsonValueKind.Array)
                return found;
        }

        return default;
    }

    public static string ReadString(
        JsonElement json,
        params string[] keys)
    {
        foreach (var key in keys)
        {
            var value = Property(json, key);

            if (value.ValueKind is
                JsonValueKind.Null or JsonValueKind.Undefined)
            {
                continue;
            }

            return value.ValueKind == JsonValueKind.String

                ? value.GetString() ?? ""

                : value.ToString();
        }

        return "";
    }

    public static int ReadInt(
        JsonElement json,
        params string[] keys)
    {
        return int.TryParse(
            ReadString(json, keys),
            out var value)
                ? value
                : 0;
    }

    public static int? ReadNullableInt(
        JsonElement json,
        string key)
    {
        var value = ReadInt(json, key);

        return value > 0 ? value : null;
    }

    public static DateTimeOffset? ReadDate(
        JsonElement json,
        string key)
    {
        return DateTimeOffset.TryParse(
            ReadString(json, key),
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal,
            out var date)
                ? date
                : null;
    }

    public static string Initials(string? value)
    {
        var parts = (value ?? "")
            .Trim()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return parts.Length == 0

            ? "BN"

            : string.Concat(
                parts.TakeLast(2)
                    .Select(x => char.ToUpperInvariant(x[0])));
    }
}

public sealed class WorkflowServiceRow
{
    public int Id { get; set; }

    public int ServiceId { get; set; }

    public string Name { get; set; } = "";

    public decimal? Price { get; set; }
}