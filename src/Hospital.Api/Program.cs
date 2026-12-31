using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

using Hospital.Application;
using Hospital.Application.Common;
using Hospital.Application.Billing;
using Hospital.Application.Interfaces;

using Hospital.Infrastructure;
using Hospital.Infrastructure.Auth;
using Hospital.Infrastructure.Persistence;

using Hospital.Api.Middlewares;
using Hospital.Api.Filters;
using Hospital.Api.Hubs;
using Hospital.Api.BackgroundServices;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// ==================== APPLICATION & INFRASTRUCTURE ====================

builder.Services.AddApplication();

builder.Services.Configure<BillingOptions>(
    builder.Configuration.GetSection("Billing"));

builder.Services.AddInfrastructure(
    builder.Configuration);

// ==================== SWAGGER ====================

builder.Services.AddOpenApi();

builder.Services.AddSwaggerGen(option =>
{
    option.AddSecurityDefinition(
        "bearer",
        new OpenApiSecurityScheme
        {
            Name = "JWT Authentication",
            Description = "Nhập JWT Access Token",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        });

    option.AddSecurityRequirement(doc =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(
                "bearer", doc)] = []
        });
});

// ==================== JWT ====================

var jwtKey = builder.Configuration["Jwt:Key"];

if (string.IsNullOrWhiteSpace(jwtKey) ||
    Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key must be at least 32 bytes.");
}

builder.Services
    .AddAuthentication(
        JwtBearerDefaults.AuthenticationScheme)

    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],

                ValidateAudience = true,
                ValidAudience = builder.Configuration["Jwt:Audience"],

                ValidateIssuerSigningKey = true,
                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtKey)),

                ValidateLifetime = true,
                RequireExpirationTime = true,
                RequireSignedTokens = true,

                ClockSkew = TimeSpan.Zero,

                RoleClaimType = ClaimTypes.Role,
                NameClaimType = ClaimTypes.Name
            };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken =
                    context.Request.Query["access_token"];

                var path =
                    context.HttpContext.Request.Path;

                if (!string.IsNullOrEmpty(accessToken) &&
                    path.StartsWithSegments("/hubs/clinic"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            },

            OnTokenValidated = async context =>
            {
                var principal = context.Principal;

                if (principal is null)
                {
                    context.Fail("Token không hợp lệ.");
                    return;
                }

                var userIdValue =
                    principal.FindFirstValue(
                        JwtRegisteredClaimNames.Sub)
                    ?? principal.FindFirstValue(
                        ClaimTypes.NameIdentifier);

                if (!int.TryParse(
                        userIdValue,
                        out var userId) ||
                    userId <= 0)
                {
                    context.Fail("Token không hợp lệ.");
                    return;
                }

                var tokenVersionValue =
                    principal.FindFirstValue("token_version");

                if (!int.TryParse(
                        tokenVersionValue,
                        out var tokenVersion) ||
                    tokenVersion < 0)
                {
                    context.Fail(
                        "Phiên đăng nhập không còn hợp lệ.");
                    return;
                }

                var db = context.HttpContext
                    .RequestServices
                    .GetRequiredService<HospitalDbContext>();

                var user = await db.Users

                    .AsNoTracking()

                    .Where(u => u.Id == userId)

                    .Select(u => new
                    {
                        u.IsActive,
                        u.TokenVersion
                    })

                    .FirstOrDefaultAsync(
                        context.HttpContext.RequestAborted);

                if (user is null || !user.IsActive)
                {
                    context.Fail(
                        "Tài khoản không còn hoạt động.");
                    return;
                }

                if (user.TokenVersion != tokenVersion)
                {
                    context.Fail(
                        "Phiên đăng nhập đã hết hiệu lực.");
                }
            }
        };
    });

builder.Services.AddAuthorization();

// ==================== CONTROLLERS ====================

builder.Services
    .AddControllers(options =>
    {
        options.Filters.Add<ClinicChangeNotificationFilter>();
        options.Filters.Add<FollowUpNotificationFilter>();
    })

    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState

                .Where(x => x.Value?.Errors.Count > 0)

                .SelectMany(x => x.Value!.Errors)

                .Select(x => x.ErrorMessage)

                .ToArray();

            var response =
                ApiResponse<string[]>.Fail(
                    "Dữ liệu đầu vào không hợp lệ.",
                    400);

            response.Data = errors;

            return new BadRequestObjectResult(response);
        };
    })

    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();

// ==================== RATE LIMITING ====================

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.AddPolicy(
        "signin",
        context => CreateIpLimiter(
            context,
            "signin",
            30,
            TimeSpan.FromMinutes(1)));

    options.AddFixedWindowLimiter(
        "patient-signup",
        limiter =>
        {
            limiter.PermitLimit = 5;
            limiter.Window = TimeSpan.FromMinutes(10);
            limiter.QueueLimit = 0;
            limiter.AutoReplenishment = true;
        });

    options.AddPolicy(
        "patient-change-password",
        context => CreateUserLimiter(
            context,
            "patient-change-password",
            5,
            TimeSpan.FromMinutes(5)));

    options.AddPolicy(
        "verify-email-request",
        context => CreateUserLimiter(
            context,
            "verify-email-request",
            5,
            TimeSpan.FromMinutes(5)));

    options.AddPolicy(
        "verify-email-confirm",
        context => CreateUserLimiter(
            context,
            "verify-email-confirm",
            10,
            TimeSpan.FromMinutes(5)));

    options.AddPolicy(
        "forgot-password",
        context => CreateIpLimiter(
            context,
            "forgot-password",
            20,
            TimeSpan.FromMinutes(5)));

    options.AddPolicy(
        "reset-password",
        context => CreateIpLimiter(
            context,
            "reset-password",
            40,
            TimeSpan.FromMinutes(5)));

    // ==================== LIVE CHAT - NEW ====================

    options.AddPolicy(
        "chat-send",
        context => CreateUserLimiter(
            context,
            "chat-send",
            30,
            TimeSpan.FromMinutes(1)));

    // ==================== RATE LIMIT RESPONSE ====================

    options.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.StatusCode =
            StatusCodes.Status429TooManyRequests;

        if (context.Lease.TryGetMetadata(
                MetadataName.RetryAfter,
                out var retryAfter))
        {
            context.HttpContext.Response.Headers[
                "Retry-After"] =
                    Math.Ceiling(
                        retryAfter.TotalSeconds)
                    .ToString(
                        System.Globalization.CultureInfo
                            .InvariantCulture);
        }

        await context.HttpContext.Response.WriteAsJsonAsync(
            ApiResponse<object>.Fail(
                "Bạn đã gửi quá nhiều yêu cầu. " +
                "Vui lòng thử lại sau.",
                429),
            cancellationToken: ct);
    };
});

// ==================== SIGNALR ====================

builder.Services.AddSignalR();

builder.Services.AddSingleton<ClinicSessionRegistry>();

builder.Services.AddHostedService<
    ClinicSessionValidationWorker>();

// ==================== GLOBAL FILTERS ====================

builder.Services.AddScoped<
    ClinicChangeNotificationFilter>();

builder.Services.AddScoped<
    FollowUpNotificationFilter>();

// ==================== FOLLOW-UP WORKER ====================

builder.Services.AddHostedService<
    FollowUpBackgroundService>();

// ==================== ACCOUNT OTP EMAIL ====================

builder.Services.AddSingleton<
    AccountOtpEmailQueue>();

builder.Services.AddSingleton<IAccountOtpEmailQueue>(
    provider => provider.GetRequiredService<
        AccountOtpEmailQueue>());

builder.Services.AddHostedService<
    AccountOtpEmailWorker>();

// ==================== BUILD ====================

var app = builder.Build();

// ==================== SEED ADMIN ====================

if (args.Contains("--seed-admin"))
{
    using var scope = app.Services.CreateScope();

    var seeder = scope.ServiceProvider
        .GetRequiredService<AdminSeeder>();

    var username =
        Environment.GetEnvironmentVariable(
            "BOOTSTRAP_ADMIN_USERNAME");

    var password =
        Environment.GetEnvironmentVariable(
            "BOOTSTRAP_ADMIN_PASSWORD");

    await seeder.SeedAsync(
        username ?? "",
        password ?? "");

    Console.WriteLine(
        "Admin created successfully.");

    return;
}

// ==================== DEVELOPMENT ====================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ==================== MIDDLEWARE ====================

app.UseMiddleware<DomainExceptionMiddleware>();

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

app.UseRateLimiter();

// ==================== CONTROLLERS ====================

var controllers = app.MapControllers();

// Áp dụng chat-send cho đúng hai action gửi tin nhắn.
// Không giới hạn các API đọc lịch sử bằng policy này.

controllers.Add(endpoint =>
{
    var action = endpoint.Metadata
        .OfType<ControllerActionDescriptor>()
        .FirstOrDefault();

    if (action?.ControllerName == "Chat" &&
        action.ActionName is
            "SendMyMessage" or "SendPatientMessage")
    {
        endpoint.Metadata.Add(
            new EnableRateLimitingAttribute(
                "chat-send"));
    }
});

// ==================== SIGNALR HUB ====================

app.MapHub<ClinicRealtimeHub>(
    "/hubs/clinic",
    options =>
    {
        options.CloseOnAuthenticationExpiration = false;
    });

app.MapGet("/", () => Results.Ok("API is running"));


app.Run();

// ==================== RATE LIMIT HELPERS ====================

static RateLimitPartition<string> CreateUserLimiter(HttpContext context, string policy, int permitLimit, TimeSpan window)
{
    var userId =
        context.User.FindFirstValue(
            JwtRegisteredClaimNames.Sub)
        ?? context.User.FindFirstValue(
            ClaimTypes.NameIdentifier);

    var key =
        !string.IsNullOrWhiteSpace(userId)
            ? $"{policy}:user:{userId}"
            : $"{policy}:ip:{GetClientIp(context)}";

    return CreateFixedWindow(
        key,
        permitLimit,
        window);
}

static RateLimitPartition<string> CreateIpLimiter(
    HttpContext context,
    string policy,
    int permitLimit,
    TimeSpan window)
{
    var key =
        $"{policy}:ip:{GetClientIp(context)}";

    return CreateFixedWindow(
        key,
        permitLimit,
        window);
}

static RateLimitPartition<string> CreateFixedWindow(
    string key,
    int permitLimit,
    TimeSpan window)
{
    return RateLimitPartition.GetFixedWindowLimiter(
        key,
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = window,
            QueueLimit = 0,
            QueueProcessingOrder =
                QueueProcessingOrder.OldestFirst,
            AutoReplenishment = true
        });
}

static string GetClientIp(HttpContext context)
{
    return context.Connection.RemoteIpAddress
        ?.ToString()
        ?? "unknown";
}