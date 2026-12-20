using System.Net.Http.Json;
using System.Text.Json;
using Hospital.BlazorServer.Models;

namespace Hospital.BlazorServer.Services;

public sealed class AuthApiClient(HttpClient http)
{
    // =====================================================
    // LOGIN
    // =====================================================

    public async Task<AuthSession> LoginAsync(
        string username,
        string password,
        CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync(
            "api/auth/signin",
            new
            {
                username,
                password
            },
            ct);

        var raw = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new ApiException(
                ExtractError(
                    raw,
                    "Sai tài khoản hoặc mật khẩu."),

                (int)response.StatusCode);
        }

        JsonDocument doc;

        try
        {
            doc = JsonDocument.Parse(raw);
        }
        catch (JsonException)
        {
            throw new ApiException(
                "Backend trả dữ liệu đăng nhập không hợp lệ.",
                502);
        }

        using (doc)
        {
            var outer = doc.RootElement;

            var success = Prop(outer, "success");

            if (success.HasValue &&
                success.Value.ValueKind == JsonValueKind.False)
            {
                throw new ApiException(
                    ExtractError(raw, "Đăng nhập thất bại."),
                    401);
            }

            var data = Prop(outer, "data") ?? outer;

            // =============================================
            // ACCESS TOKEN
            // =============================================

            var token = Str(
                data,
                "accessToken",
                "token",
                "jwt",
                "access_token");

            if (string.IsNullOrWhiteSpace(token))
            {
                throw new ApiException(
                    "Backend không trả AccessToken.",
                    502);
            }

            // Đọc thông tin JWT do Backend trả về.
            // Việc xác thực chữ ký JWT vẫn thực hiện ở API.

            var payload = ReadJwtPayload(token);

            if (payload.ValueKind != JsonValueKind.Object)
            {
                throw new ApiException(
                    "AccessToken không đúng định dạng JWT.",
                    502);
            }

            // =============================================
            // JWT EXPIRATION
            // =============================================

            // Luôn lấy thời gian hết hạn từ exp của JWT.
            // Không khai báo cứng 60 phút tại Frontend.

            var expiresAt = ReadTokenExpiration(payload);

            if (expiresAt <= DateTimeOffset.UtcNow.AddSeconds(30))
            {
                throw new ApiException(
                    "Token đã hết hạn hoặc sắp hết hạn.",
                    401);
            }

            // =============================================
            // USER ID
            // =============================================

            var userId = Int(
                payload,

                "nameid",

                "sub",

                "userId",

                "id",

                "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"

            ) ?? 0;

            // =============================================
            // USERNAME
            // =============================================

            var userName = Str(
                payload,

                "unique_name",

                "name",

                "username",

                "preferred_username",

                "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name"

            ) ?? username;

            // =============================================
            // ROLES
            // =============================================

            var roles = Strings(
                payload,

                "role",

                "roles",

                "http://schemas.microsoft.com/ws/2008/06/identity/claims/role");

            // =============================================
            // PERMISSIONS
            // =============================================

            var permissions = Strings(
                data,
                "permissions",
                "permission");

            if (permissions.Count == 0)
            {
                permissions = Strings(
                    payload,
                    "permissions",
                    "permission");
            }

            // =============================================
            // VALIDATE USER
            // =============================================

            if (userId <= 0 || roles.Count == 0)
            {
                throw new ApiException(
                    "JWT không chứa UserId hoặc Role hợp lệ.",
                    403);
            }

            // =============================================
            // AUTH SESSION
            // =============================================

            return new AuthSession
            {
                Token = token,

                UserId = userId,

                UserName = userName,

                ExpiresAtUtc = expiresAt,

                Roles = roles,

                Permissions = permissions
            };
        }
    }

    // =====================================================
    // READ TOKEN EXPIRATION
    // =====================================================

    private static DateTimeOffset ReadTokenExpiration(
        JsonElement payload)
    {
        var exp = Prop(payload, "exp");

        if (!exp.HasValue)
        {
            throw new ApiException(
                "JWT không chứa thời hạn exp.",
                502);
        }

        long seconds;

        if (exp.Value.ValueKind == JsonValueKind.Number)
        {
            if (!exp.Value.TryGetInt64(out seconds))
            {
                throw new ApiException(
                    "Thời hạn JWT không hợp lệ.",
                    502);
            }
        }
        else if (exp.Value.ValueKind == JsonValueKind.String)
        {
            if (!long.TryParse(
                exp.Value.GetString(),
                out seconds))
            {
                throw new ApiException(
                    "Thời hạn JWT không hợp lệ.",
                    502);
            }
        }
        else
        {
            throw new ApiException(
                "Thời hạn JWT không hợp lệ.",
                502);
        }

        try
        {
            return DateTimeOffset
                .FromUnixTimeSeconds(seconds)
                .ToUniversalTime();
        }
        catch (ArgumentOutOfRangeException)
        {
            throw new ApiException(
                "Thời hạn JWT nằm ngoài phạm vi hợp lệ.",
                502);
        }
    }

    // =====================================================
    // EXTRACT API ERROR
    // =====================================================

    private static string ExtractError(
        string raw,
        string fallback)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);

            return Str(
                doc.RootElement,
                "message",
                "error")

                ?? fallback;
        }
        catch (JsonException)
        {
            return fallback;
        }
    }

    // =====================================================
    // JSON PROPERTY
    // =====================================================

    private static JsonElement? Prop(
        JsonElement obj,
        string name)
    {
        if (obj.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var property in obj.EnumerateObject())
        {
            if (string.Equals(
                property.Name,

                name,

                StringComparison.OrdinalIgnoreCase))
            {
                return property.Value;
            }
        }

        return null;
    }

    // =====================================================
    // READ STRING
    // =====================================================

    private static string? Str(
        JsonElement obj,
        params string[] names)
    {
        foreach (var name in names)
        {
            var value = Prop(obj, name);

            if (value is null)
            {
                continue;
            }

            if (value.Value.ValueKind == JsonValueKind.String)
            {
                var text = value.Value.GetString();

                if (!string.IsNullOrWhiteSpace(text))
                {
                    return text;
                }
            }

            if (value.Value.ValueKind == JsonValueKind.Number)
            {
                return value.Value.GetRawText();
            }
        }

        return null;
    }

    // =====================================================
    // READ INTEGER
    // =====================================================

    private static int? Int(
        JsonElement obj,
        params string[] names)
    {
        var text = Str(obj, names);

        return int.TryParse(text, out var result)

            ? result

            : null;
    }

    // =====================================================
    // READ ROLES AND PERMISSIONS
    // =====================================================

    private static List<string> Strings(
        JsonElement obj,
        params string[] names)
    {
        var result = new List<string>();

        foreach (var name in names)
        {
            var value = Prop(obj, name);

            if (value is null)
                continue;

            if (value.Value.ValueKind == JsonValueKind.String)
            {
                result.AddRange(
                    (value.Value.GetString() ?? "")

                        .Split(
                            ',',

                            StringSplitOptions.RemoveEmptyEntries |

                            StringSplitOptions.TrimEntries));
            }
            else if (value.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in value.Value.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        var text = item.GetString();

                        if (!string.IsNullOrWhiteSpace(text))
                        {
                            result.Add(text.Trim());
                        }
                    }
                    else if (item.ValueKind == JsonValueKind.Object)
                    {
                        var text = Str(
                            item,

                            "roleName",

                            "permissionName",

                            "name");

                        if (!string.IsNullOrWhiteSpace(text))
                        {
                            result.Add(text.Trim());
                        }
                    }
                }
            }
        }

        return result

            .Where(x => !string.IsNullOrWhiteSpace(x))

            .Distinct(StringComparer.OrdinalIgnoreCase)

            .ToList();
    }

    // =====================================================
    // READ JWT PAYLOAD
    // =====================================================

    private static JsonElement ReadJwtPayload(string token)
    {
        try
        {
            var segments = token.Split('.');

            if (segments.Length != 3)
            {
                return default;
            }

            var payload = segments[1]

                .Replace('-', '+')

                .Replace('_', '/');

            payload = payload.PadRight(

                (payload.Length + 3) / 4 * 4,

                '=');

            var bytes = Convert.FromBase64String(payload);

            using var doc = JsonDocument.Parse(bytes);

            return doc.RootElement.Clone();
        }
        catch (Exception ex)
            when (ex is JsonException or FormatException)
        {
            return default;
        }
    }
}