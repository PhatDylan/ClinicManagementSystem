using System.Globalization;
using System.Text.Json;

namespace Hospital.BlazorServer.Services;

public static class ClinicRecordUi
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    public static JsonElement Prop(JsonElement json, string key)
    {
        if (json.ValueKind != JsonValueKind.Object)
            return default;

        foreach (var item in json.EnumerateObject())
        {
            if (item.Name.Equals(
                key, StringComparison.OrdinalIgnoreCase))
                return item.Value;
        }

        return default;
    }

    public static JsonElement Unwrap(JsonElement json)
    {
        var data = Prop(json, "data");

        return data.ValueKind == JsonValueKind.Object
            ? data
            : json;
    }

    public static string Str(JsonElement json, string key)
    {
        var value = Prop(json, key);

        return value.ValueKind is
            JsonValueKind.Null or JsonValueKind.Undefined
            ? ""
            : value.ToString();
    }

    public static int Int(JsonElement json, string key)
    {
        return int.TryParse(Str(json, key), out var value)
            ? value
            : 0;
    }

    public static decimal Dec(JsonElement json, string key)
    {
        return decimal.TryParse(
            Str(json, key),
            NumberStyles.Any,
            CultureInfo.InvariantCulture,
            out var value)
            ? value
            : 0;
    }

    public static bool Bool(JsonElement json, string key)
    {
        return bool.TryParse(Str(json, key), out var value)
            && value;
    }

    public static bool HasBool(JsonElement json, string key)
    {
        return Prop(json, key).ValueKind is
            JsonValueKind.True or JsonValueKind.False;
    }

    public static JsonElement FindArray(JsonElement json)
    {
        if (json.ValueKind == JsonValueKind.Array)
            return json;

        if (json.ValueKind != JsonValueKind.Object)
            return default;

        foreach (var key in new[]
        {
            "data", "items", "results", "records",
            "appointments", "orders", "services",
            "packages", "requests"
        })
        {
            var result = FindArray(Prop(json, key));

            if (result.ValueKind == JsonValueKind.Array)
                return result;
        }

        return default;
    }

    public static List<JsonElement> Rows(JsonElement json)
    {
        var array = FindArray(json);

        if (array.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException(
                "API không trả danh sách dữ liệu hợp lệ.");
        }

        return array.EnumerateArray()
            .Select(x => x.Clone())
            .ToList();
    }

    public static List<JsonElement> Children(
        JsonElement json, string key)
    {
        var array = Prop(json, key);

        return array.ValueKind == JsonValueKind.Array
            ? array.EnumerateArray()
                .Select(x => x.Clone())
                .ToList()
            : [];
    }

    public static string Status(JsonElement json)
    {
        return Str(json, "status")
            .Trim()
            .ToLowerInvariant()
            .Replace("_", "")
            .Replace("-", "")
            .Replace(" ", "");
    }

    public static string AppointmentState(JsonElement json)
    {
        return Status(json) switch
        {
            "0" or "booked" => "booked",
            "1" or "waiting" or "checkedin" => "waiting",
            "2" or "inprogress" => "inprogress",
            "3" or "completed" => "completed",
            "4" or "cancelled" or "canceled" => "cancelled",
            "5" or "pendingfollowup" => "pendingfollowup",
            "6" or "missed" => "missed",
            _ => Status(json)
        };
    }

    public static string AppointmentLabel(JsonElement json)
    {
        return AppointmentState(json) switch
        {
            "booked" => "Đã đặt lịch",
            "waiting" => "Chờ khám",
            "inprogress" => "Đang khám",
            "completed" => "Hoàn thành",
            "cancelled" => "Đã hủy",
            "pendingfollowup" => "Chờ xác nhận tái khám",
            "missed" => "Bỏ hẹn",
            _ => "Chưa xác định"
        };
    }

    public static bool IsFollowUpAppointment(JsonElement json)
        => Int(json, "previousMedicalRecordId") > 0;

    public static string FollowUpDateLabel(JsonElement json)
    {
        var raw = Str(json, "followUpProposedDate");

        return DateOnly.TryParseExact(
            raw,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var date)

            ? date.ToString("dd/MM/yyyy", Vi)

            : "Chưa xác định";
    }

    public static bool IsDraft(JsonElement json)
        => Status(json) is "draft" or "0";

    public static bool IsCompleted(JsonElement json)
        => Status(json) is "completed" or "1";

    public static bool IsConfirmed(JsonElement json)
        => Status(json) is "confirmed" or "1";

    public static bool OrderCancelled(JsonElement json)
        => Status(json) is "cancelled" or "canceled" or "3";

    public static bool OrderCompleted(JsonElement json)
        => Status(json) is "completed" or "2";

    public static string OrderLabel(JsonElement json)
    {
        return Status(json) switch
        {
            "ordered" or "0" => "Chờ thực hiện",
            "inprogress" or "1" => "Đang thực hiện",
            "completed" or "2" => "Đã hoàn thành",
            "cancelled" or "canceled" or "3" => "Đã hủy",
            _ => Str(json, "status")
        };
    }

    public static string RecordLabel(JsonElement json)
    {
        if (IsDraft(json))
            return "Đang khám";

        if (IsCompleted(json))
            return "Đã hoàn thành";

        return "Chưa xác định";
    }

    public static string PrescriptionLabel(JsonElement json)
    {
        return Status(json) switch
        {
            "draft" or "0" => "Bản nháp",
            "confirmed" or "1" => "Đã xác nhận",
            "dispensed" => "Đã cấp thuốc",
            "cancelled" or "canceled" => "Đã hủy",
            _ => Str(json, "status")
        };
    }

    public static bool HasRecordFlags(JsonElement json)
    {
        return HasBool(json, "hasLabOrders")
            && HasBool(json, "hasPrescription");
    }

    public static bool SummaryReady(JsonElement json)
    {
        return HasRecordFlags(json)
            && HasBool(json, "hasPendingLabOrders")
            && HasBool(json, "hasPendingServiceOrders")
            && HasBool(json, "hasUnconfirmedPrescription")
            && Prop(json, "labResults").ValueKind
                == JsonValueKind.Array
            && Prop(json, "serviceOrders").ValueKind
                == JsonValueKind.Array
            && (!Bool(json, "hasPrescription")
                || Prop(json, "prescription").ValueKind
                    == JsonValueKind.Object);
    }

    public static bool CanCreateLab(JsonElement json)
    {
        return IsDraft(json)
            && HasRecordFlags(json)
            && !Bool(json, "hasLabOrders");
    }

    public static bool CanCreatePrescription(JsonElement json)
    {
        return IsDraft(json)
            && HasRecordFlags(json)
            && !Bool(json, "hasPrescription");
    }

    public static bool CanFinish(JsonElement json)
    {
        return IsDraft(json)
            && SummaryReady(json)
            && !string.IsNullOrWhiteSpace(
                Str(json, "diagnosis"))
            && !string.IsNullOrWhiteSpace(
                Str(json, "treatment"))
            && !Bool(json, "hasPendingLabOrders")
            && !Bool(json, "hasPendingServiceOrders")
            && !Bool(json, "hasUnconfirmedPrescription");
    }

    public static string PatientName(JsonElement json)
    {
        var name = Str(json, "patientName");

        return string.IsNullOrWhiteSpace(name)
            ? $"Bệnh nhân #{Int(json, "patientId")}"
            : name;
    }

    public static string Display(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? "Chưa cập nhật"
            : value;
    }

    public static string Money(decimal amount)
        => amount.ToString("N0", Vi) + " ₫";

    public static DateTimeOffset ReadTime(
        JsonElement json, string key)
    {
        return DateTimeOffset.TryParse(
            Str(json, key),
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal,
            out var value)
            ? value
            : default;
    }

    public static string DateText(
        JsonElement json, string key)
    {
        var date = ReadTime(json, key);

        return date == default
            ? "—"
            : date.ToOffset(TimeSpan.FromHours(7))
                .ToString("dd/MM/yyyy - HH:mm", Vi);
    }

    public static DateTime? BirthDate(JsonElement json)
    {
        var raw = Str(json, "patientDateOfBirth");

        if (raw.Length >= 10 &&
            DateTime.TryParseExact(
                raw[..10],
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            var today = DateTimeOffset.UtcNow
                .ToOffset(TimeSpan.FromHours(7)).Date;

            if (date > DateTime.MinValue && date <= today)
                return date;
        }

        return null;
    }

    public static string BirthDateText(JsonElement json)
    {
        var birth = BirthDate(json);

        return birth.HasValue
            ? birth.Value.ToString("dd/MM/yyyy", Vi)
            : "Chưa cập nhật";
    }

    public static string Age(JsonElement json)
    {
        var birth = BirthDate(json);

        if (!birth.HasValue)
            return "Chưa cập nhật";

        var today = DateTimeOffset.UtcNow
            .ToOffset(TimeSpan.FromHours(7)).Date;

        var age = today.Year - birth.Value.Year;

        if (birth.Value.AddYears(age) > today)
            age--;

        return $"{age} tuổi";
    }

    public static string Gender(JsonElement json)
    {
        var gender = Str(json, "patientGender").Trim();

        return gender.ToLowerInvariant() switch
        {
            "male" or "nam" or "m" => "Nam",
            "female" or "nữ" or "nu" or "f" => "Nữ",
            "other" or "khác" or "khac" => "Khác",
            "" or "unknown" => "Chưa cập nhật",
            _ => gender
        };
    }
}