using Hospital.Application.Auth;
using Hospital.Application.Mappings;
using Hospital.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Hospital.Application.Permissions;
using Hospital.Application.Users;
using Hospital.Application.Patients;
using Hospital.Application.Appointments;
using Hospital.Application.MedicalRecords;
using Hospital.Application.LabResults;
using Hospital.Application.ServiceOrders;
using Hospital.Application.Pharmacy;
using Hospital.Application.Billing;
using Hospital.Application.Reports;
using Hospital.Application.Doctors;
using Hospital.Application.MedicationStock;
using Hospital.Application.LabRequests;
using Hospital.Application.Notifications;
using Hospital.Application.AccountRecoveryOtps;
using Hospital.Domain.Interfaces;
using Hospital.Application.StaffProfiles;
using Hospital.Application.ConsultationRooms;
using Hospital.Application.Chat;

namespace Hospital.Application;
    

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddAutoMapper(cfg => { }, typeof(MappingProfile).Assembly);

        services.AddScoped<IAuthService, AuthService>();

        services.AddScoped<IServiceCatalogService, ServiceCatalogService>();
        
        services.AddScoped<IPermissionService, PermissionService>();
        
        services.AddScoped<IUserManagementService, UserManagementService>();

        services.AddScoped<IPatientService, PatientService>();

        services.AddScoped<IAppointmentService, AppointmentService>();

        services.AddScoped<IMedicalRecordService, MedicalRecordService>();

        services.AddScoped<ILabResultService, LabResultService>();

        services.AddScoped<IServiceOrderService, ServiceOrderService>();

        services.AddScoped<IPharmacyService, PharmacyService>();

        services.AddScoped<IBillingService, BillingService>();

        services.AddScoped<IReportService, ReportService>();

        services.AddScoped<IDoctorService, DoctorService>();

        services.AddScoped<IMedicationStockService, MedicationStockService>();

        services.AddScoped<ILabRequestService, LabRequestService>();

        services.AddScoped<INotificationService, NotificationService>();

        services.AddScoped<PharmacistReadService>();

        services.AddScoped<IAccountRecoveryService, AccountRecoveryService>();

        services.AddScoped<IStaffProfileService, StaffProfileService>();

        services.AddScoped<IConsultationRoomService, ConsultationRoomService>();

        services.AddScoped<IChatService, ChatService>();



        return services;
    }
}