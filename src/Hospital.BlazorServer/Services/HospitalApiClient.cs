using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Hospital.BlazorServer.Models;

using Microsoft.AspNetCore.Components;

namespace Hospital.BlazorServer.Services;

public sealed class HospitalApiClient
{
    private readonly HttpClient _http;

    private readonly ClinicSessionContext _session;

    private readonly IHttpClientFactory _httpClients;

    private readonly NavigationManager _navigation;

    private const string SessionValidationUrl =
        "api/auth/recovery-email/status";

    private static readonly JsonSerializerOptions Options =
        new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };

    public HospitalApiClient(
        HttpClient http,
        ClinicSessionContext session,
        IHttpClientFactory httpClients,
        NavigationManager navigation)
    {
        _http = http;

        _session = session;

        _httpClients = httpClients;

        _navigation = navigation;
    }

    // ==================== GET ====================

    public Task<T?> GetAsync<T>(
        string path,
        string token,
        CancellationToken ct = default)
    {
        return SendAsync<T>(
            HttpMethod.Get,
            path,
            null,
            token,
            null,
            ct);
    }

    // ==================== POST ====================

    public Task<T?> PostAsync<T>(
        string path,
        object payload,
        string token,
        string? sessionKey = null,
        CancellationToken ct = default)
    {
        return SendAsync<T>(
            HttpMethod.Post,
            path,
            payload,
            token,
            sessionKey,
            ct);
    }

    // ==================== PUT ====================

    public Task<T?> PutAsync<T>(
        string path,
        object payload,
        string token,
        string? sessionKey = null,
        CancellationToken ct = default)
    {
        return SendAsync<T>(
            HttpMethod.Put,
            path,
            payload,
            token,
            sessionKey,
            ct);
    }

    // ==================== PATCH ====================

    public Task<T?> PatchAsync<T>(
        string path,
        object? payload,
        string token,
        CancellationToken ct = default,
        string? sessionKey = null)
    {
        return SendAsync<T>(
            HttpMethod.Patch,
            path,
            payload ?? new { },
            token,
            sessionKey,
            ct);
    }

    // ==================== DELETE ====================

    public Task<T?> DeleteAsync<T>(
        string path,
        string token,
        string? sessionKey = null,
        CancellationToken ct = default)
    {
        return SendAsync<T>(
            HttpMethod.Delete,
            path,
            null,
            token,
            sessionKey,
            ct);
    }

    // ==================== SEND REQUEST ====================

    private async Task<T?> SendAsync<T>(
        HttpMethod method,
        string path,
        object? payload,
        string token,
        string? explicitSessionKey,
        CancellationToken ct)
    {
        var relativePath = path.TrimStart('/');

        if (Uri.TryCreate(
                relativePath,
                UriKind.Absolute,
                out _) ||
            relativePath.Contains('\\'))
        {
            throw new ArgumentException(
                "Đường dẫn API không hợp lệ.",
                nameof(path));
        }

        using var request = new HttpRequestMessage(
            method,
            relativePath);

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);

        if (payload is not null)
        {
            request.Content = JsonContent.Create(
                payload,
                payload.GetType());
        }

        if (method != HttpMethod.Get)
        {
            AddSessionKeyHeader(
                request,
                explicitSessionKey);
        }

        using var response =
            await _http.SendAsync(request, ct);

        // ==================== HANDLE EXPIRED SESSION ====================

        if (response.StatusCode ==
            HttpStatusCode.Unauthorized)
        {
            var isValidationRequest =
                string.Equals(
                    relativePath,
                    SessionValidationUrl,
                    StringComparison.OrdinalIgnoreCase);

            var sessionInvalid = isValidationRequest

                || await IsSessionInvalidAsync(
                    token,
                    ct);

            if (sessionInvalid)
            {
                RedirectToSignIn();

                throw new ApiException(
                    "Phiên đăng nhập đã hết hiệu lực. " +
                    "Vui lòng đăng nhập lại.",
                    401);
            }
        }

        return await ReadAsync<T>(response, ct);
    }

    // ==================== CHECK JWT ====================

    private async Task<bool> IsSessionInvalidAsync(
        string token,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token))
            return true;

        try
        {
            using var client =
                _httpClients.CreateClient(
                    "SessionValidationApi");

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                SessionValidationUrl);

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            using var response =
                await client.SendAsync(request, ct);

            return response.StatusCode is
                HttpStatusCode.Unauthorized or
                HttpStatusCode.Forbidden;
        }
        catch (HttpRequestException)
        {
            // Chưa đủ căn cứ kết luận JWT bị thu hồi.

            return false;
        }
        catch (OperationCanceledException)
            when (!ct.IsCancellationRequested)
        {
            return false;
        }
    }

    // ==================== REDIRECT ====================

    private void RedirectToSignIn()
    {
        var currentPath = _navigation
            .ToAbsoluteUri(_navigation.Uri)
            .AbsolutePath;

        if (string.Equals(
                currentPath,
                "/signin",
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        // ForceLoad tạo HTTP request mới.
        // Program.cs sẽ kiểm tra và xóa Cookie
        // nếu JWT thực sự không còn hiệu lực.

        _navigation.NavigateTo(
            "/signin?error=" +
            Uri.EscapeDataString(
                "Phiên đăng nhập đã hết hiệu lực. " +
                "Vui lòng đăng nhập lại."),
            forceLoad: true,
            replace: true);
    }

    // ==================== SESSION KEY HEADER ====================

    private void AddSessionKeyHeader(
        HttpRequestMessage request,
        string? explicitSessionKey)
    {
        var sessionKey = _session.SessionKey;

        if (Guid.TryParse(
                explicitSessionKey,
                out var explicitGuid) &&

            explicitGuid != Guid.Empty)
        {
            sessionKey =
                explicitGuid.ToString("N");
        }

        request.Headers.TryAddWithoutValidation(
            "X-Session-Key",
            sessionKey);
    }

    // ==================== PARSE API RESPONSE ====================

    private static async Task<T?> ReadAsync<T>(
        HttpResponseMessage response,
        CancellationToken ct)
    {
        var content =
            await response.Content.ReadAsStringAsync(ct);

        if (string.IsNullOrWhiteSpace(content))
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new ApiException(
                    $"API trả {(int)response.StatusCode}.",
                    (int)response.StatusCode);
            }

            return default;
        }

        if (!response.IsSuccessStatusCode)
        {
            string? errorMessage = null;

            try
            {
                using var document = JsonDocument.Parse(content);
                var root = document.RootElement;

                if (root.ValueKind == JsonValueKind.Object &&
                    (root.TryGetProperty("message", out var message) ||
                     root.TryGetProperty("Message", out message)) &&
                    message.ValueKind == JsonValueKind.String)
                {
                    errorMessage = message.GetString();
                }
            }
            catch (JsonException)
            {
                throw new ApiException(
                    $"API trả {(int)response.StatusCode}.",
                    (int)response.StatusCode);
            }

            throw new ApiException(
                string.IsNullOrWhiteSpace(errorMessage)
                    ? $"API trả {(int)response.StatusCode}."
                    : errorMessage,
                (int)response.StatusCode);
        }

        try
        {
            var envelope =
                JsonSerializer.Deserialize<ApiEnvelope<T>>(
                    content,
                    Options);

            if (envelope is null)
            {
                throw new ApiException(
                    "API không trả dữ liệu hợp lệ.",
                    response.IsSuccessStatusCode
                        ? 502
                        : (int)response.StatusCode);
            }

            if (!envelope.Success)
            {
                throw new ApiException(
                    envelope.Message ??
                        "API từ chối yêu cầu.",
                    (int)response.StatusCode);
            }

            return envelope.Data;
        }
        catch (JsonException)
        {
            throw new ApiException(
                "Định dạng dữ liệu API không hợp lệ.",
                response.IsSuccessStatusCode
                    ? 502
                    : (int)response.StatusCode);
        }
    }
}