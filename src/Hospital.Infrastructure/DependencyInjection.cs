using System.Globalization;

using Hospital.Application.Interfaces;
using Hospital.Application.AccountRecoveryOtps;

using Hospital.Domain.Interfaces;

using Hospital.Infrastructure.Auth;
using Hospital.Infrastructure.Email;
using Hospital.Infrastructure.Persistence;
using Hospital.Infrastructure.Repositories;

using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Hospital.Infrastructure.Caching;

namespace Hospital.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration config)
    {
        // ==================== DATABASE ====================

        services.AddDbContext<HospitalDbContext>(
            options => options.UseSqlServer(
                config.GetConnectionString("HospitalDb")));

        // ==================== BASE REPOSITORY ====================

        services.AddScoped(
            typeof(IRepositoryBase<,>),
            typeof(RepositoryBase<,>));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ==================== USER ====================

        services.AddScoped<IUserRepository, UserRepository>();

        // ==================== PASSWORD HASHER ====================

        services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();

        // ==================== JWT ====================

        services.AddScoped<IJwtService, JwtService>();

        // =====================================================
        // ACCOUNT RECOVERY OPTIONS - NEW
        // =====================================================

        var recoverySection = config.GetSection(
            AccountRecoveryOptions.SectionName);

        var recoveryOptions = new AccountRecoveryOptions
        {
            OtpExpirationMinutes = ReadInt(
                recoverySection,
                "OtpExpirationMinutes",
                5),

            ResendCooldownSeconds = ReadInt(
                recoverySection,
                "ResendCooldownSeconds",
                60),

            MaxSendAttempts = ReadInt(
                recoverySection,
                "MaxSendAttempts",
                3),

            SendWindowMinutes = ReadInt(
                recoverySection,
                "SendWindowMinutes",
                15),

            MaxVerifyAttempts = ReadInt(
                recoverySection,
                "MaxVerifyAttempts",
                5),

            VerifyWindowMinutes = ReadInt(
                recoverySection,
                "VerifyWindowMinutes",
                15)
        };

        // Kiểm tra cấu hình OTP.

        recoveryOptions.Validate();

        // Đăng ký Options để AccountRecoveryService sử dụng.

        services.AddSingleton<AccountRecoveryOptions>(
            recoveryOptions);

        // ==================== ACCOUNT OTP PROTECTOR ====================

        services.AddScoped<
            IAccountOtpProtector,
            AccountOtpProtector>();

        // ==================== ACCOUNT RECOVERY REPOSITORY ====================

        services.AddScoped<
            IAccountRecoveryRepository,
            AccountRecoveryRepository>();

        // =====================================================
        // EMAIL SETTINGS
        // =====================================================

        var emailSection = config.GetSection(
            EmailSettings.SectionName);

        var emailSettings = new EmailSettings
        {
            Host = emailSection["Host"]
                ?? "smtp.gmail.com",

            Port = ReadInt(
                emailSection,
                "Port",
                587),

            Username = emailSection["Username"]
                ?? string.Empty,

            Password = emailSection["Password"]
                ?? string.Empty,

            SenderName = emailSection["SenderName"]
                ?? "Phòng khám Đa khoa An Nhiên",

            SenderEmail = emailSection["SenderEmail"]
                ?? string.Empty,

            TimeoutSeconds = ReadInt(
                emailSection,
                "TimeoutSeconds",
                20)
        };

        services.AddSingleton(emailSettings);

        // ==================== EMAIL SERVICE ====================

        services.AddScoped<IEmailService, EmailService>();

        // ==================== ADMIN SEED ====================

        services.AddScoped<AdminSeeder>();

        // ==================== PERMISSIONS ====================

        services.AddScoped<
            IPermissionRepository,
            PermissionRepository>();

        services.AddSingleton<
            IAuthorizationPolicyProvider,
            PermissionPolicyProvider>();

        services.AddScoped<
            IAuthorizationHandler,
            PermissionAuthorizationHandler>();

        // ==================== USERS ====================

        services.AddScoped<
            IUserManagementRepository,
            UserManagementRepository>();

        // ==================== PATIENTS ====================

        services.AddScoped<
            IPatientRepository,
            PatientRepository>();

        // ==================== APPOINTMENTS ====================

        services.AddScoped<
            IAppointmentRepository,
            AppointmentRepository>();

        // ==================== MEDICAL RECORDS ====================

        services.AddScoped<
            IMedicalRecordRepository,
            MedicalRecordRepository>();

        // ==================== LAB RESULTS ====================

        services.AddScoped<
            ILabResultRepository,
            LabResultRepository>();

        // ==================== SERVICE ORDERS ====================

        services.AddScoped<
            IServiceOrderRepository,
            ServiceOrderRepository>();

        // ==================== PHARMACY ====================

        services.AddScoped<
            IPharmacyRepository,
            PharmacyRepository>();

        // ==================== BILLING ====================

        services.AddScoped<
            IBillingRepository,
            BillingRepository>();

        // ==================== REPORTS ====================

        services.AddScoped<
            IReportRepository,
            ReportRepository>();

        // ==================== DOCTORS ====================

        services.AddScoped<
            IDoctorRepository,
            DoctorRepository>();

        // ==================== AUTH ====================

        services.AddScoped<
            IAuthRepository,
            AuthRepository>();

        // ==================== MEDICATION STOCK ====================

        services.AddScoped<
            IMedicationStockRepository,
            MedicationStockRepository>();

        // ==================== LAB REQUESTS ====================

        services.AddScoped<
            ILabRequestRepository,
            LabRequestRepository>();

        // ==================== SERVICES ====================

        services.AddScoped<
            IServiceRepository,
            ServiceRepository>();

        // ==================== NOTIFICATIONS ====================

        services.AddScoped<
            INotificationRepository,
            NotificationRepository>();

        // ==================== FOLLOW UP NOTIFICATIONS ====================

        services.AddScoped<
            IFollowUpNotificationRepository,
            FollowUpNotificationRepository>();


        // ==================== STAFF PROFILE ====================
        services.AddScoped<
            IStaffProfileRepository,
            StaffProfileRepository>();

        // ==================== CONSULTATION ROOM ====================

        services.AddScoped<IConsultationRoomRepository, ConsultationRoomRepository>();

        // ==================== CHAT ====================
        services.AddScoped<IChatRepository, ChatRepository>();
        

        // ==================== REDIS CACHE ====================

        var redisConnection = config["Redis:ConnectionStrings"] ?? "localhost:6379";

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnection;
            options.InstanceName = "ClinicSystem_";
        });

        services.AddScoped<ICacheService, RedisCacheService>();



        return services;
    }

    // =====================================================
    // CONFIGURATION HELPER
    // =====================================================

    private static int ReadInt(
        IConfiguration section,
        string key,
        int defaultValue)
    {
        var value = section[key];

        if (string.IsNullOrWhiteSpace(value))
            return defaultValue;

        if (!int.TryParse(
                value,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var result))
        {
            throw new InvalidOperationException(
                $"Cấu hình {key} phải là số nguyên.");
        }

        return result;
    }
}