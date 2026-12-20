using Hospital.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Persistence;

public class HospitalDbContext(
    DbContextOptions<HospitalDbContext> options)
    : DbContext(options)
{
    // ==================== AUTH / RBAC ====================

    public DbSet<User> Users => Set<User>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<RolePermission> RolePermissions
        => Set<RolePermission>();

    public DbSet<StaffProfile> StaffProfiles
        => Set<StaffProfile>();

    // ==================== ACCOUNT RECOVERY ====================

    public DbSet<AccountOtpChallenge> AccountOtpChallenges
        => Set<AccountOtpChallenge>();

    // ==================== PATIENT ====================

    public DbSet<Patient> Patients => Set<Patient>();

    // ==================== DOCTOR ====================

    public DbSet<Doctor> Doctors => Set<Doctor>();

    public DbSet<DoctorSchedule> DoctorSchedules
        => Set<DoctorSchedule>();

    public DbSet<DoctorScheduleNotification>
        DoctorScheduleNotifications
        => Set<DoctorScheduleNotification>();

    public DbSet<DoctorScheduleOverride> DoctorScheduleOverrides
        => Set<DoctorScheduleOverride>();

    public DbSet<UserNotification> UserNotifications
        => Set<UserNotification>();

    // ==================== CLINIC ROOMS ====================

    public DbSet<ConsultationRoom> ConsultationRooms
        => Set<ConsultationRoom>();

    public DbSet<AppointmentRoomHistory> AppointmentRoomHistories
        => Set<AppointmentRoomHistory>();

    // ==================== LIVE CHAT - NEW ====================

    public DbSet<ChatMessage> ChatMessages
        => Set<ChatMessage>();

    // ==================== APPOINTMENTS ====================

    public DbSet<Appointment> Appointments
        => Set<Appointment>();

    public DbSet<AppointmentRegisteredService> AppointmentRegisteredServices
        => Set<AppointmentRegisteredService>();

    // ==================== MEDICAL RECORD ====================

    public DbSet<MedicalRecord> MedicalRecords
        => Set<MedicalRecord>();

    // ==================== SERVICES ====================

    public DbSet<Service> Services
        => Set<Service>();

    public DbSet<ServiceOrder> ServiceOrders
        => Set<ServiceOrder>();

    // ==================== LABORATORY ====================

    public DbSet<LabResult> LabResults
        => Set<LabResult>();

    public DbSet<LabPackage> LabPackages
        => Set<LabPackage>();

    public DbSet<LabPackageItem> LabPackageItems
        => Set<LabPackageItem>();

    public DbSet<LabRequest> LabRequests
        => Set<LabRequest>();

    // ==================== MEDICATIONS ====================

    public DbSet<Medication> Medications
        => Set<Medication>();

    public DbSet<MedicationBatch> MedicationBatches
        => Set<MedicationBatch>();

    // ==================== PRESCRIPTIONS ====================

    public DbSet<Prescription> Prescriptions
        => Set<Prescription>();

    public DbSet<PrescriptionDetail> PrescriptionDetails
        => Set<PrescriptionDetail>();

    public DbSet<MedicationDispensation> MedicationDispensations
        => Set<MedicationDispensation>();

    public DbSet<PrescriptionPreparationLine> PrescriptionPreparationLines
        => Set<PrescriptionPreparationLine>();

    // ==================== MEDICATION STOCK ====================

    public DbSet<MedicationStockDocument> MedicationStockDocuments
        => Set<MedicationStockDocument>();

    public DbSet<MedicationStockDocumentLine> MedicationStockDocumentLines
        => Set<MedicationStockDocumentLine>();

    public DbSet<MedicationStockDocumentLineBatch> MedicationStockDocumentLineBatches
        => Set<MedicationStockDocumentLineBatch>();

    // ==================== BILLING ====================

    public DbSet<Invoice> Invoices
        => Set<Invoice>();

    public DbSet<InvoiceDetail> InvoiceDetails
        => Set<InvoiceDetail>();

    public DbSet<Payment> Payments
        => Set<Payment>();

    // ==================== MEDICATION STOCKTAKE ====================

    public DbSet<MedicationStocktake> MedicationStocktakes
    => Set<MedicationStocktake>();

    public DbSet<MedicationStocktakeAllocation> MedicationStocktakeAllocations
    => Set<MedicationStocktakeAllocation>();


    public DbSet<MedicationStocktakeBatchSnapshot> MedicationStocktakeBatchSnapshots =>
        Set<MedicationStocktakeBatchSnapshot>();


    // =====================================================
    // MODEL CREATING
    // =====================================================

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ==================== APPLY CONFIGURATIONS ====================

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(HospitalDbContext).Assembly);

        // ==================== USER INDEX ====================

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique()
            .HasDatabaseName("UX_Users_Username");

        // ==================== TOKEN VERSION ====================

        modelBuilder.Entity<User>()
            .Property(u => u.TokenVersion)
            .HasDefaultValue(0)
            .IsRequired();

        // ==================== STAFF / ADMIN RECOVERY EMAIL ====================

        modelBuilder.Entity<User>()
            .Property(u => u.RecoveryEmail)
            .HasMaxLength(100)
            .IsRequired(false);

        modelBuilder.Entity<User>()
            .Property(u => u.EmailVerifiedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired(false);

        // ==================== PATIENT RECOVERY EMAIL ====================

        modelBuilder.Entity<Patient>()
            .Property(p => p.RecoveryEmail)
            .HasMaxLength(100)
            .IsRequired(false);

        modelBuilder.Entity<Patient>()
            .Property(p => p.EmailVerifiedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired(false);

        // ==================== DOCTOR INDEX ====================

        modelBuilder.Entity<Doctor>()
            .HasIndex(d => d.UserId)
            .IsUnique()
            .HasFilter("[UserId] IS NOT NULL")
            .HasDatabaseName("UX_Doctors_UserId");

        // ==================== RBAC SEED ====================

        RbacSeed.Seed(modelBuilder);

    }
}