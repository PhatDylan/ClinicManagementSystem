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
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;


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

// ==================== TAB-SCOPED AUTHENTICATION ====================

builder.Services.AddScoped<TabAuthStateProvider>();

builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
    sp.GetRequiredService<TabAuthStateProvider>());

// builder.Services.AddAuthentication(
//     CookieAuthenticationDefaults.AuthenticationScheme)
//     .AddCookie(options =>
//     {
//         options.LoginPath = "/signin";
//         options.AccessDeniedPath = "/access-denied";
//     });

builder.Services.AddAuthorizationCore();

builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, BlazorPassThroughAuthorizationHandler>();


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

    client.DefaultRequestHeaders.CacheControl =
        new CacheControlHeaderValue
        {
            NoCache = true,
            NoStore = true
        };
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

// app.UseAuthentication();

// app.UseAuthorization();

app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// ==================== SIGN IN ====================

// app.MapPost(
//     "/account/signin",
//     async (
//         HttpContext context,
//         AuthApiClient api,
//         IAntiforgery antiforgery) =>
//     {
//         try
//         {
//             await antiforgery.ValidateRequestAsync(context);
//         }
//         catch (AntiforgeryValidationException)
//         {
//             return Results.Redirect(
//                 "/signin?error=" +
//                 Uri.EscapeDataString(
//                     "Phiên trang đã thay đổi do đăng nhập ở tab khác. Vui lòng thử đăng nhập lại."));
//         }

//         var form = await context.Request.ReadFormAsync();

//         string username =
//             form["username"].ToString().Trim();

//         string password =
//             form["password"].ToString();

//         if (string.IsNullOrWhiteSpace(username) ||
//             string.IsNullOrWhiteSpace(password))
//         {
//             return Results.Redirect(
//                 "/signin?error=" +
//                 Uri.EscapeDataString(
//                     "Vui lòng nhập username và password."));
//         }

//         try
//         {
//             // ==================== AUTHENTICATION ====================

//             var auth = await api.LoginAsync(
//                 username,
//                 password);

//             // ==================== CHECK ROLE ====================

//             var actor = NavigationCatalog.Actors
//                 .FirstOrDefault(a =>
//                     auth.Roles.Contains(
//                         a.Role,
//                         StringComparer.OrdinalIgnoreCase));

//             if (actor is null)
//             {
//                 return Results.Redirect(
//                     "/signin?error=" +
//                     Uri.EscapeDataString(
//                         "Tài khoản chưa được cấp Role phù hợp."));
//             }

//             // ==================== CHECK JWT EXPIRATION ====================

//             var now = DateTimeOffset.UtcNow;

//             if (auth.ExpiresAtUtc <= now)
//             {
//                 return Results.Redirect(
//                     "/signin?error=" +
//                     Uri.EscapeDataString(
//                         "Token đăng nhập đã hết hạn."));
//             }

//             // ==================== CLAIMS ====================

//             var claims = new List<Claim>
//             {
//                 new(
//                     ClaimTypes.NameIdentifier,
//                     auth.UserId.ToString()),

//                 new(
//                     ClaimTypes.Name,
//                     auth.UserName),

//                 new(
//                     "access_token",
//                     auth.Token),

//                 new(
//                     "jwt_expires_at",
//                     auth.ExpiresAtUtc.ToString("O"))
//             };

//             foreach (var role in auth.Roles)
//             {
//                 claims.Add(
//                     new Claim(
//                         ClaimTypes.Role,
//                         role));
//             }

//             foreach (var permission in auth.Permissions)
//             {
//                 claims.Add(
//                     new Claim(
//                         "permission",
//                         permission));
//             }

//             // ==================== PRINCIPAL ====================

//             var identity = new ClaimsIdentity(
//                 claims,
//                 CookieAuthenticationDefaults
//                     .AuthenticationScheme);

//             var principal = new ClaimsPrincipal(identity);

//             // ==================== COOKIE EXPIRATION ====================

//             var maximumCookieExpiresAt =
//                 now.Add(sessionLifetime);

//             var cookieExpiresAt =
//                 auth.ExpiresAtUtc < maximumCookieExpiresAt

//                     ? auth.ExpiresAtUtc

//                     : maximumCookieExpiresAt;

//             // ==================== SIGN IN COOKIE ====================

//             await context.SignInAsync(
//                 CookieAuthenticationDefaults
//                     .AuthenticationScheme,

//                 principal,

//                 new AuthenticationProperties
//                 {
//                     IsPersistent = true,

//                     ExpiresUtc = cookieExpiresAt,

//                     AllowRefresh = true
//                 });

//             return Results.Redirect(actor.Home);
//         }
//         catch (ApiException ex)
//         {
//             return Results.Redirect(
//                 "/signin?error=" +
//                 Uri.EscapeDataString(ex.Message));
//         }
//         catch (HttpRequestException)
//         {
//             return Results.Redirect(
//                 "/signin?error=" +
//                 Uri.EscapeDataString(
//                     "Không kết nối được Hospital.Api."));
//         }
//         catch (TaskCanceledException)
//         {
//             return Results.Redirect(
//                 "/signin?error=" +
//                 Uri.EscapeDataString(
//                     "Backend phản hồi quá chậm."));
//         }
//     });

// ==================== SIGN OUT ====================

// app.MapPost(
//     "/account/signout",
//     async (
//         HttpContext context,
//         IAntiforgery antiforgery) =>
//     {
//         if (context.User.Identity?.IsAuthenticated != true)
//         {
//             return Results.Redirect("/signin");
//         }

//         try
//         {
//             await antiforgery.ValidateRequestAsync(context);
//         }
//         catch (AntiforgeryValidationException)
//         {
//             // Nếu token lệch do đã thao tác ở tab khác, vẫn cho đăng xuất sạch sẽ
//         }

//         await context.SignOutAsync(
//             CookieAuthenticationDefaults
//                 .AuthenticationScheme);

//         return Results.Redirect("/signin");
//     });


app.Run();

file sealed class BlazorPassThroughAuthorizationHandler : IAuthorizationMiddlewareResultHandler
{
    public Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        return next(context);
    }
}
