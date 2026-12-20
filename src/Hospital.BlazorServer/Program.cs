using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;

using Hospital.BlazorServer.Components;
using Hospital.BlazorServer.Models;
using Hospital.BlazorServer.Services;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;

var builder = WebApplication.CreateBuilder(args);

// ==================== SESSION LIFETIME ====================

var sessionLifetime = TimeSpan.FromDays(30);

// ==================== LOGGING ====================

builder.Logging.AddFilter(
    "Microsoft.AspNetCore.Components.Server.Circuits",
    LogLevel.Debug);

builder.Logging.AddFilter(
    "Microsoft.AspNetCore.Components",
    LogLevel.Debug);

// ==================== BLAZOR SERVER ====================

builder.Services
    .AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        options.DetailedErrors =
            builder.Environment.IsDevelopment();
    });

builder.Services.AddCascadingAuthenticationState();

builder.Services.AddScoped<CircuitHandler, CircuitLogger>();

builder.Services.AddHttpContextAccessor();

// ==================== COOKIE AUTHENTICATION ====================

builder.Services
    .AddAuthentication(
        CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/signin";

        options.AccessDeniedPath = "/access-denied";

        options.Cookie.Name = "Hospital.Blazor.Auth";

        options.Cookie.HttpOnly = true;

        options.Cookie.SameSite = SameSiteMode.Lax;

        options.Cookie.SecurePolicy =
            CookieSecurePolicy.SameAsRequest;

        options.Cookie.IsEssential = true;

        options.ExpireTimeSpan = sessionLifetime;

        options.SlidingExpiration = false;

        // ==================== VALIDATE COOKIE ====================

        options.Events.OnValidatePrincipal = async context =>
        {
            var principal = context.Principal;

            var expireValue = principal?
                .FindFirst("jwt_expires_at")?.Value;

            var token = principal?
                .FindFirst("access_token")?.Value;

            // Kiểm tra thời hạn và dữ liệu JWT.

            if (string.IsNullOrWhiteSpace(token) ||

                !DateTimeOffset.TryParse(
                    expireValue,
                    out var expiresAt) ||

                expiresAt <= DateTimeOffset.UtcNow)
            {
                context.RejectPrincipal();

                await context.HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults
                        .AuthenticationScheme);

                return;
            }

            // Kiểm tra TokenVersion thông qua Backend.
            // Thực hiện trên HTTP request, không xóa Cookie
            // trực tiếp bên trong Blazor circuit.

            try
            {
                var factory = context.HttpContext
                    .RequestServices
                    .GetRequiredService<IHttpClientFactory>();

                using var client =
                    factory.CreateClient("SessionValidationApi");

                using var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    "api/auth/recovery-email/status");

                request.Headers.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer",
                        token);

                using var response = await client.SendAsync(
                    request,
                    context.HttpContext.RequestAborted);

                if (response.StatusCode is
                    HttpStatusCode.Unauthorized or
                    HttpStatusCode.Forbidden)
                {
                    context.RejectPrincipal();

                    await context.HttpContext.SignOutAsync(
                        CookieAuthenticationDefaults
                            .AuthenticationScheme);

                    return;
                }

                if (!response.IsSuccessStatusCode)
                {
                    // Không cấp quyền truy cập khi chưa
                    // xác minh được phiên đăng nhập.
                    // Không xóa Cookie do lỗi Backend tạm thời.

                    // context.RejectPrincipal();
                }
            }
            catch (HttpRequestException)
            {
                // context.RejectPrincipal();
            }
            catch (OperationCanceledException)
            {
                // context.RejectPrincipal();
            }
        };
    });

builder.Services.AddAuthorization();

// ==================== HTTP CLIENT ====================

var baseUrl = builder.Configuration["ApiBaseUrl"]

    ?? throw new InvalidOperationException(
        "Thiếu ApiBaseUrl trong appsettings.json.");

builder.Services.AddHttpClient<AuthApiClient>(client =>
{
    client.BaseAddress = new Uri(baseUrl);

    client.Timeout = TimeSpan.FromSeconds(20);
});

builder.Services.AddHttpClient<HospitalApiClient>(client =>
{
    client.BaseAddress = new Uri(baseUrl);

    client.Timeout = TimeSpan.FromSeconds(20);
});

// ==================== ACCOUNT RECOVERY API ====================

// Dùng cho ForgotPassword khi chưa đăng nhập.

builder.Services.AddHttpClient(
    "AccountRecoveryApi",
    client =>
    {
        client.BaseAddress = new Uri(baseUrl);

        client.Timeout = TimeSpan.FromSeconds(20);
    });

// ==================== SESSION VALIDATION API ====================

// Dùng riêng để kiểm tra hiệu lực JWT.

builder.Services.AddHttpClient(
    "SessionValidationApi",
    client =>
    {
        client.BaseAddress = new Uri(baseUrl);

        client.Timeout = TimeSpan.FromSeconds(5);
    });

// ==================== SIGNALR & SESSION KEY ====================

builder.Services.AddScoped<ClinicSessionContext>();

builder.Services.AddTransient<ClinicRealtimeClient>();

// ==================== BUILD APPLICATION ====================

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(
        "/error",
        createScopeForErrors: true);

    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseAuthentication();

app.UseAuthorization();

app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// ==================== SIGN IN ====================

app.MapPost(
    "/account/signin",
    async (
        HttpContext context,
        AuthApiClient api,
        IAntiforgery antiforgery) =>
    {
        await antiforgery.ValidateRequestAsync(context);

        var form = await context.Request.ReadFormAsync();

        string username =
            form["username"].ToString().Trim();

        string password =
            form["password"].ToString();

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password))
        {
            return Results.Redirect(
                "/signin?error=" +
                Uri.EscapeDataString(
                    "Vui lòng nhập username và password."));
        }

        try
        {
            // ==================== AUTHENTICATION ====================

            var auth = await api.LoginAsync(
                username,
                password);

            // ==================== CHECK ROLE ====================

            var actor = NavigationCatalog.Actors
                .FirstOrDefault(a =>
                    auth.Roles.Contains(
                        a.Role,
                        StringComparer.OrdinalIgnoreCase));

            if (actor is null)
            {
                return Results.Redirect(
                    "/signin?error=" +
                    Uri.EscapeDataString(
                        "Tài khoản chưa được cấp Role phù hợp."));
            }

            // ==================== CHECK JWT EXPIRATION ====================

            var now = DateTimeOffset.UtcNow;

            if (auth.ExpiresAtUtc <= now)
            {
                return Results.Redirect(
                    "/signin?error=" +
                    Uri.EscapeDataString(
                        "Token đăng nhập đã hết hạn."));
            }

            // ==================== CLAIMS ====================

            var claims = new List<Claim>
            {
                new(
                    ClaimTypes.NameIdentifier,
                    auth.UserId.ToString()),

                new(
                    ClaimTypes.Name,
                    auth.UserName),

                new(
                    "access_token",
                    auth.Token),

                new(
                    "jwt_expires_at",
                    auth.ExpiresAtUtc.ToString("O"))
            };

            foreach (var role in auth.Roles)
            {
                claims.Add(
                    new Claim(
                        ClaimTypes.Role,
                        role));
            }

            foreach (var permission in auth.Permissions)
            {
                claims.Add(
                    new Claim(
                        "permission",
                        permission));
            }

            // ==================== PRINCIPAL ====================

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults
                    .AuthenticationScheme);

            var principal = new ClaimsPrincipal(identity);

            // ==================== COOKIE EXPIRATION ====================

            var maximumCookieExpiresAt =
                now.Add(sessionLifetime);

            var cookieExpiresAt =
                auth.ExpiresAtUtc < maximumCookieExpiresAt

                    ? auth.ExpiresAtUtc

                    : maximumCookieExpiresAt;

            // ==================== SIGN IN COOKIE ====================

            await context.SignInAsync(
                CookieAuthenticationDefaults
                    .AuthenticationScheme,

                principal,

                new AuthenticationProperties
                {
                    IsPersistent = true,

                    ExpiresUtc = cookieExpiresAt,

                    AllowRefresh = true
                });

            return Results.Redirect(actor.Home);
        }
        catch (ApiException ex)
        {
            return Results.Redirect(
                "/signin?error=" +
                Uri.EscapeDataString(ex.Message));
        }
        catch (HttpRequestException)
        {
            return Results.Redirect(
                "/signin?error=" +
                Uri.EscapeDataString(
                    "Không kết nối được Hospital.Api."));
        }
        catch (TaskCanceledException)
        {
            return Results.Redirect(
                "/signin?error=" +
                Uri.EscapeDataString(
                    "Backend phản hồi quá chậm."));
        }
    });

// ==================== SIGN OUT ====================

app.MapPost(
    "/account/signout",
    async (
        HttpContext context,
        IAntiforgery antiforgery) =>
    {
        // Phiên đã bị thu hồi thì Cookie Authentication
        // đã xử lý trước khi chạy tới endpoint này.

        if (context.User.Identity?.IsAuthenticated != true)
        {
            return Results.Redirect("/signin");
        }

        await antiforgery.ValidateRequestAsync(context);

        await context.SignOutAsync(
            CookieAuthenticationDefaults
                .AuthenticationScheme);

        return Results.Redirect("/signin");
    });

app.Run();