using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hospital.Infrastructure.Persistence;

// Restrict deletion by default: financial and clinical history must remain intact.
public sealed class UserConfig : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("Users");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("UserID");
        b.Property(x => x.Username).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Username).IsUnique();
        b.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
    }
}

public sealed class RoleConfig : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.ToTable("Roles");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("RoleID");
        b.Property(x => x.RoleName).HasMaxLength(40).IsRequired();
        b.HasIndex(x => x.RoleName).IsUnique();
        b.Property(x => x.Description).HasMaxLength(200);
    }
}

public sealed class PermissionConfig : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> b)
    {
        b.ToTable("Permissions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("PermissionID");
        b.Property(x => x.PermissionName).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.PermissionName).IsUnique();
        b.Property(x => x.Description).HasMaxLength(200);
    }
}

public sealed class UserRoleConfig : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> b)
    {
        b.ToTable("UserRoles");
        b.HasKey(x => new { x.UserId, x.RoleId });
        b.Property(x => x.UserId).HasColumnName("UserID");
        b.Property(x => x.RoleId).HasColumnName("RoleID");
        b.HasOne(x => x.User).WithMany(x => x.UserRoles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Role).WithMany(x => x.UserRoles).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RolePermissionConfig : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> b)
    {
        b.ToTable("RolePermissions");
        b.HasKey(x => new { x.RoleId, x.PermissionId });
        b.Property(x => x.RoleId).HasColumnName("RoleID");
        b.Property(x => x.PermissionId).HasColumnName("PermissionID");
        b.HasOne(x => x.Role).WithMany(x => x.RolePermissions).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Permission).WithMany(x => x.RolePermissions).HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class StaffProfileConfig : IEntityTypeConfiguration<StaffProfile>
{
    public void Configure(EntityTypeBuilder<StaffProfile> b)
    {
        b.ToTable("StaffProfiles");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("StaffID");
        b.HasIndex(x => x.UserId).IsUnique();
        b.HasOne(x => x.User).WithOne(x => x.StaffProfile).HasForeignKey<StaffProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(20);
        b.Property(x => x.Email).HasMaxLength(100);
        b.Property(x => x.IsActive).HasDefaultValue(true);
    }
}

public sealed class PatientConfig : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> b)
    {
        b.ToTable("Patients");

        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasColumnName("PatientID");

        // ==================== USER ACCOUNT ====================

        b.HasIndex(x => x.UserId)
            .IsUnique()
            .HasFilter("[UserId] IS NOT NULL");

        b.HasOne(x => x.User)
            .WithOne(x => x.Patient)
            .HasForeignKey<Patient>(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==================== PERSONAL INFORMATION ====================

        b.Property(x => x.FullName)
            .HasMaxLength(100)
            .IsRequired();

        b.Property(x => x.DateOfBirth)
            .HasColumnType("date");

        b.Property(x => x.Gender)
            .HasMaxLength(20)
            .IsRequired();

        // ==================== CONTACT INFORMATION ====================

        b.Property(x => x.Phone)
            .HasMaxLength(20);

        b.Property(x => x.Email)
            .HasMaxLength(100)
            .IsRequired(false);

        b.Property(x => x.Address)
            .HasMaxLength(250);

        b.HasIndex(x => x.Phone);
    }
}
public sealed class DoctorConfig : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> b)
    {
        b.ToTable("Doctors");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("DoctorID");
        b.HasIndex(x => x.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");
        b.HasOne(x => x.User).WithOne(x => x.Doctor).HasForeignKey<Doctor>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Specialty).HasMaxLength(100).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(20);
        b.Property(x => x.Email).HasMaxLength(100);
        b.Property(x => x.IsActive).HasDefaultValue(true);
    }
}

public sealed class DoctorScheduleConfig : IEntityTypeConfiguration<DoctorSchedule>
{
    public void Configure(EntityTypeBuilder<DoctorSchedule> b)
    {
        b.ToTable("DoctorSchedules");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("DoctorScheduleID");
        b.HasOne(x => x.Doctor).WithMany(x => x.DoctorSchedules).HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.StartTime).HasColumnType("time(0)");
        b.Property(x => x.EndTime).HasColumnType("time(0)");
        b.HasCheckConstraint("CK_DoctorSchedules_Time", "[StartTime] < [EndTime]");
        b.HasCheckConstraint("CK_DoctorSchedules_Day", "[DayOfWeek] BETWEEN 0 AND 6");
        b.HasIndex(x => new { x.DoctorId, x.DayOfWeek, x.StartTime, x.EndTime }).IsUnique();
    }
}

public sealed class DoctorScheduleOverrideConfig
    : IEntityTypeConfiguration<DoctorScheduleOverride>
{
    public void Configure(EntityTypeBuilder<DoctorScheduleOverride> b)
    {
        b.ToTable("DoctorScheduleOverrides");
        b.HasKey(x => x.Id);

        b.HasOne(x => x.DoctorSchedule)
            .WithMany()
            .HasForeignKey(x => x.DoctorScheduleId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Doctor)
            .WithMany()
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.ConsultationRoom)
            .WithMany()
            .HasForeignKey(x => x.ConsultationRoomId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Property(x => x.Date)
            .HasColumnType("date");

        b.Property(x => x.StartTime)
            .HasColumnType("time(0)");

        b.Property(x => x.EndTime)
            .HasColumnType("time(0)");

        b.Property(x => x.CreatedAtUtc)
            .HasColumnType("datetime2(0)");

        b.HasCheckConstraint(
            "CK_DoctorScheduleOverrides_Time",
            "[StartTime] < [EndTime]");

        b.HasIndex(x => new
        {
            x.DoctorScheduleId,
            x.Date
        })
            .IsUnique()
            .HasDatabaseName(
                "UX_DoctorScheduleOverrides_Schedule_Date");

        b.HasIndex(x => new
        {
            x.DoctorId,
            x.Date
        })
            .HasDatabaseName(
                "IX_DoctorScheduleOverrides_Doctor_Date");
    }
}

public sealed class AppointmentConfig : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> b)
    {

        b.ToTable("Appointments");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("AppointmentID");
        b.HasOne(x => x.Patient)
            .WithMany(x => x.Appointments)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Doctor)
            .WithMany(x => x.Appointments)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.AppointmentDate).HasColumnType("datetime2(0)");
        b.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        b.Property(x => x.DurationMinutes).HasDefaultValue(30);
        b.Property(x => x.Notes).HasMaxLength(500);
        b.ToTable("Appointments", table =>
        {
            table.HasCheckConstraint(
                "CK_Appointments_Duration",
                "[DurationMinutes] > 0 AND " +
                "[DurationMinutes] <= 240");
        });

        b.HasIndex(x => new
        {
            x.DoctorId,
            x.AppointmentDate
        });

        b.HasIndex(x => new
        {
            x.PatientId,
            x.AppointmentDate
        });

        b.HasOne(x => x.PreviousMedicalRecord)
            .WithOne(x => x.FollowUpAppointment)
            .HasForeignKey<Appointment>(
                x => x.PreviousMedicalRecordId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);

        b.HasIndex(x => x.PreviousMedicalRecordId)
            .IsUnique()
            .HasFilter(
                "[PreviousMedicalRecordId] IS NOT NULL")
            .HasDatabaseName(
                "UX_Appointments_PreviousMedicalRecordId");

        b.Property(x => x.FollowUpProposedDate)
            .HasColumnType("date");

        b.Property(x => x.FollowUpNotes)
            .HasMaxLength(2000);

        b.Property(x => x.IsFreeFollowUp)
            .HasDefaultValue(false);

        b.Property(x => x.FollowUpRequestedAt)
            .HasColumnType("datetime2(0)");

        b.Property(x => x.FollowUpConfirmedAt)
            .HasColumnType("datetime2(0)");

        b.Property(x => x.FollowUpReminderSentAt)
            .HasColumnType("datetime2(0)");

        b.Property(x => x.CheckedInAt)
            .HasColumnType("datetime2(0)");

        b.Property(x => x.CancellationReason)
            .HasMaxLength(500);


        b.HasOne<User>()
            .WithMany()
            .HasForeignKey(
                x => x.FollowUpConfirmedByUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);

        b.HasIndex(x => new
        {
            x.Status,
            x.FollowUpProposedDate
        })
        .HasDatabaseName(
            "IX_Appointments_FollowUp_Status_ProposedDate");

        b.HasIndex(x => new
        {
            x.Status,
            x.AppointmentDate
        })
        .HasDatabaseName(
            "IX_Appointments_Status_AppointmentDate");
    }
}

public sealed class MedicalRecordConfig : IEntityTypeConfiguration<MedicalRecord>
{
    public void Configure(EntityTypeBuilder<MedicalRecord> b)
    {
        b.ToTable("MedicalRecords");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("MedicalRecordID");
        b.HasIndex(x => x.AppointmentId).IsUnique();
        b.HasOne(x => x.Appointment).WithOne(x => x.MedicalRecord).HasForeignKey<MedicalRecord>(x => x.AppointmentId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.Symptoms).HasMaxLength(2000);
        b.Property(x => x.Diagnosis).HasMaxLength(2000);
        b.Property(x => x.Treatment).HasMaxLength(2000);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
    }
}


public sealed class ServiceConfig : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> b)
    {
        b.ToTable("Services");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("ServiceID");
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.Price).HasPrecision(18, 2);
        b.Property(x => x.IsActive).IsRequired();
        b.Property(x => x.RequiresLabResult).IsRequired();
        b.Property(x => x.Category).HasConversion<string>().HasMaxLength(30).IsRequired().HasDefaultValue(ServiceCategory.Unclassified);
        b.HasIndex(x => x.Name).IsUnique().HasFilter("[IsActive] = 1").HasDatabaseName("UX_Services_Name");
        b.HasCheckConstraint("CK_Services_Price", "[Price] >= 0");
    }
}


public sealed class ServiceOrderConfig : IEntityTypeConfiguration<ServiceOrder>
{
    public void Configure(EntityTypeBuilder<ServiceOrder> b)
    {
        b.ToTable("ServiceOrders");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("ServiceOrderID");
        b.HasOne(x => x.MedicalRecord).WithMany(x => x.ServiceOrders).HasForeignKey(x => x.MedicalRecordId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Service).WithMany(x => x.ServiceOrders).HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.OrderedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UnitPrice).HasPrecision(18, 2);
        b.Property(x => x.Notes).HasMaxLength(500);
        b.HasIndex(x => new
        {
            x.MedicalRecordId,
            x.ServiceId
        })
        .IsUnique().HasFilter("[Status] <> 'Cancelled'").HasDatabaseName("UX_ServiceOrders_ActiveRecordService");
        b.HasCheckConstraint("CK_ServiceOrders_Price", "[UnitPrice] >= 0");
    }
}

public sealed class LabResultConfig : IEntityTypeConfiguration<LabResult>
{
    public void Configure(EntityTypeBuilder<LabResult> b)
    {
        b.ToTable("LabResults");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("LabResultID");
        b.HasIndex(x => x.ServiceOrderId).IsUnique();
        b.HasOne(x => x.ServiceOrder).WithOne(x => x.LabResult).HasForeignKey<LabResult>(x => x.ServiceOrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Technician).WithMany().HasForeignKey(x => x.TechnicianUserId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.ResultText).HasMaxLength(4000).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
    }
}


public sealed class MedicationConfig : IEntityTypeConfiguration<Medication>
{
    public void Configure(EntityTypeBuilder<Medication> b)
    {
        b.ToTable("Medications");

        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("MedicationID");

        b.Property(x => x.Name).HasMaxLength(150).IsRequired();

        b.Property(x => x.Unit).HasMaxLength(30).IsRequired();

        b.Property(x => x.Description).HasMaxLength(500);

        b.Property(x => x.Price).HasPrecision(18, 2);

        b.Property(x => x.Stock).IsRequired();

        b.Property(x => x.ReservedStock).IsRequired().HasDefaultValue(0);

        b.Ignore(x => x.AvailableStock);

        b.Property(x => x.RowVersion).IsRowVersion();

        b.Property(x => x.LowStockThreshold).IsRequired().HasDefaultValue(10);

        b.HasCheckConstraint("CK_Medications_LowStockThreshold", "[LowStockThreshold] >= 0");

        b.HasCheckConstraint("CK_Medications_Price", "[Price] >= 0");

        b.HasCheckConstraint("CK_Medications_Stock", "[Stock] >= 0");

        b.HasCheckConstraint("CK_Medications_ReservedStock", "[ReservedStock] >= 0 " + "AND [ReservedStock] <= [Stock]");
    }
}


public sealed class PrescriptionConfig : IEntityTypeConfiguration<Prescription>
{
    public void Configure(EntityTypeBuilder<Prescription> b)
    {
        b.ToTable("Prescriptions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("PrescriptionID");
        b.HasIndex(x => x.MedicalRecordId).IsUnique();
        b.HasOne(x => x.MedicalRecord).WithOne(x => x.Prescription).HasForeignKey<Prescription>(x => x.MedicalRecordId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
    }
}

public sealed class PrescriptionDetailConfig : IEntityTypeConfiguration<PrescriptionDetail>
{
    public void Configure(EntityTypeBuilder<PrescriptionDetail> b)
    {
        b.ToTable("PrescriptionDetails");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("PrescriptionDetailID");
        b.HasOne(x => x.Prescription).WithMany(x => x.Details).HasForeignKey(x => x.PrescriptionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Medication).WithMany(x => x.PrescriptionDetails).HasForeignKey(x => x.MedicationId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.Dosage).HasMaxLength(300).IsRequired();
        b.Property(x => x.UnitPrice).HasPrecision(18, 2);
        b.HasIndex(x => new { x.PrescriptionId, x.MedicationId }).IsUnique();
        b.HasCheckConstraint("CK_PrescriptionDetails_Quantity", "[Quantity] > 0");
        b.HasCheckConstraint("CK_PrescriptionDetails_Price", "[UnitPrice] >= 0");
    }
}

public sealed class MedicationDispensationConfig : IEntityTypeConfiguration<MedicationDispensation>
{
    public void Configure(EntityTypeBuilder<MedicationDispensation> b)
    {
        b.ToTable("MedicationDispensations");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("MedicationDispensationID");
        b.HasOne(x => x.PrescriptionDetail).WithMany(x => x.Dispensations).HasForeignKey(x => x.PrescriptionDetailId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Pharmacist).WithMany().HasForeignKey(x => x.PharmacistUserId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.DispensedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.Notes).HasMaxLength(500);
        b.HasIndex(x => x.PrescriptionDetailId).IsUnique();
        b.HasCheckConstraint("CK_MedicationDispensations_Quantity", "[QuantityDispensed] > 0");
    }
}

public sealed class InvoiceConfig : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> b)
    {
        b.ToTable("Invoices");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("InvoiceID");
        b.HasIndex(x => x.AppointmentId).IsUnique();
        b.HasOne(x => x.Appointment).WithOne(x => x.Invoice).HasForeignKey<Invoice>(x => x.AppointmentId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.TotalAmount).HasPrecision(18, 2);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasCheckConstraint("CK_Invoices_Total", "[TotalAmount] >= 0");
    }
}

public sealed class InvoiceDetailConfig : IEntityTypeConfiguration<InvoiceDetail>
{
    public void Configure(EntityTypeBuilder<InvoiceDetail> b)
    {
        b.ToTable("InvoiceDetails");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("InvoiceDetailID");
        b.HasOne(x => x.Invoice).WithMany(x => x.Details).HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.ItemType).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Description).HasMaxLength(250).IsRequired();
        b.Property(x => x.UnitPrice).HasPrecision(18, 2);
        b.Property(x => x.LineTotal).HasPrecision(18, 2);
        b.HasCheckConstraint("CK_InvoiceDetails_Quantity", "[Quantity] > 0");
        b.HasCheckConstraint("CK_InvoiceDetails_Amounts", "[UnitPrice] >= 0 AND [LineTotal] = [Quantity] * [UnitPrice]");
    }
}
public sealed class PaymentConfig : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        b.ToTable("Payments");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("PaymentID");
        b.HasOne(x => x.Invoice).WithMany(x => x.Payments).HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.CollectedBy).WithMany().HasForeignKey(x => x.CollectedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.Method).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.Property(x => x.CashReceived).HasPrecision(18, 2);
        b.Property(x => x.ChangeGiven).HasPrecision(18, 2);
        b.Property(x => x.PaidAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.Notes).HasMaxLength(500);
        b.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0 AND [CashReceived] >= 0 AND [ChangeGiven] >= 0");
        b.HasCheckConstraint("CK_Payments_Cash", "[Method] <> 'Cash' OR ([CashReceived] >= [Amount] AND [ChangeGiven] = [CashReceived] - [Amount])");
    }
}

public sealed class PrescriptionPreparationLineConfig : IEntityTypeConfiguration<PrescriptionPreparationLine>
{
    public void Configure(EntityTypeBuilder<PrescriptionPreparationLine> b)
    {
        b.ToTable("PrescriptionPreparationLines");

        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasColumnName("PrescriptionPreparationLineID");

        // Một dòng đơn thuốc chỉ có một dòng phiếu soạn.
        b.HasIndex(x => x.PrescriptionDetailId)
            .IsUnique();

        // Liên kết đến chi tiết đơn thuốc.
        b.HasOne(x => x.PrescriptionDetail)
            .WithMany()
            .HasForeignKey(x => x.PrescriptionDetailId)
            .OnDelete(DeleteBehavior.Restrict);

        // Dược sĩ thực hiện soạn thuốc.
        b.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.PharmacistUserId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Property(x => x.PickedQuantity)
            .IsRequired();

        b.Property(x => x.IsVerified)
            .IsRequired();

        b.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        b.ToTable(t =>
            t.HasCheckConstraint(
                "CK_PrescriptionPreparationLines_Quantity",
                "[PickedQuantity] >= 0"));
    }
}


public sealed class MedicationStockDocumentConfig : IEntityTypeConfiguration<MedicationStockDocument>
{
    public void Configure(EntityTypeBuilder<MedicationStockDocument> b)
    {
        b.ToTable("MedicationStockDocuments");

        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("MedicationStockDocumentID");

        b.Property(x => x.Type)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        b.Property(x => x.Source)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        b.Property(x => x.RequestId)
            .IsRequired();

        b.Property(x => x.PostedAt)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        b.Property(x => x.Notes)
            .HasMaxLength(500);

        // Chống tạo cùng một chứng từ hai lần.
        b.HasIndex(x => x.RequestId)
            .IsUnique();

        // Một đơn thuốc chỉ có một phiếu xuất tự động.
        b.HasIndex(x => x.PrescriptionId)
            .IsUnique()
            .HasFilter("[PrescriptionId] IS NOT NULL");

        b.HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Prescription)
            .WithMany()
            .HasForeignKey(x => x.PrescriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Lines)
            .WithOne(x => x.Document)
            .HasForeignKey(x => x.MedicationStockDocumentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class MedicationStockDocumentLineConfig : IEntityTypeConfiguration<MedicationStockDocumentLine>
{
    public void Configure(EntityTypeBuilder<MedicationStockDocumentLine> b)
    {
        b.ToTable("MedicationStockDocumentLines");

        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("MedicationStockDocumentLineID");

        b.Property(x => x.Quantity).IsRequired();

        b.Property(x => x.UnitCost).HasPrecision(18, 2);

        b.HasOne(x => x.Medication)
            .WithMany()
            .HasForeignKey(x => x.MedicationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Một loại thuốc chỉ xuất hiện một lần trong cùng một phiếu.
        b.HasIndex(x => new
        {
            x.MedicationStockDocumentId,
            x.MedicationId
        }).IsUnique();

        b.HasCheckConstraint("CK_StockDocumentLines_Quantity", "[Quantity] > 0");

        b.HasCheckConstraint("CK_StockDocumentLines_UnitCost", "[UnitCost] IS NULL OR [UnitCost] >= 0");
    }
}


public sealed class AppointmentRegisteredServiceConfig : IEntityTypeConfiguration<AppointmentRegisteredService>
{
    public void Configure(EntityTypeBuilder<AppointmentRegisteredService> b)
    {
        b.ToTable("AppointmentRegisteredServices");

        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("AppointmentRegisteredServiceID");

        b.Property(x => x.RegisteredAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.Appointment)
            .WithMany(x => x.RegisteredServices)
            .HasForeignKey(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Service)
            .WithMany(x => x.AppointmentRegistrations)
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // Không đăng ký trùng một dịch vụ
        // trong cùng một lịch khám.
        b.HasIndex(x => new
        {
            x.AppointmentId,
            x.ServiceId
        }).IsUnique();
    }
}


public sealed class LabPackageConfig : IEntityTypeConfiguration<LabPackage>
{
    public void Configure(EntityTypeBuilder<LabPackage> b)
    {
        b.ToTable("LabPackages");

        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasColumnName("LabPackageID");

        b.Property(x => x.Name)
            .HasMaxLength(150)
            .IsRequired();

        b.Property(x => x.Description)
            .HasMaxLength(500);

        b.Property(x => x.CreatedAt)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasIndex(x => x.Name).IsUnique();
    }
}

public sealed class LabPackageItemConfig : IEntityTypeConfiguration<LabPackageItem>
{
    public void Configure(EntityTypeBuilder<LabPackageItem> b)
    {
        b.ToTable("LabPackageItems");

        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasColumnName("LabPackageItemID");

        b.HasOne(x => x.LabPackage)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.LabPackageId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Service)
            .WithMany(x => x.LabPackageItems)
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new
        {
            x.LabPackageId,
            x.ServiceId
        }).IsUnique();
    }
}

public sealed class LabRequestConfig : IEntityTypeConfiguration<LabRequest>
{
    public void Configure(EntityTypeBuilder<LabRequest> b)
    {
        b.ToTable("LabRequests");

        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasColumnName("LabRequestID");

        b.Property(x => x.RequestKey)
            .IsRequired();

        b.HasIndex(x => x.RequestKey)
            .IsUnique();

        b.Property(x => x.Notes)
            .HasMaxLength(500);

        b.Property(x => x.RequestedAt)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.MedicalRecord)
            .WithMany(x => x.LabRequests)
            .HasForeignKey(x => x.MedicalRecordId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.DoctorUser)
            .WithMany()
            .HasForeignKey(x => x.DoctorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.LabPackage)
            .WithMany(x => x.LabRequests)
            .HasForeignKey(x => x.LabPackageId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.ServiceOrders)
            .WithOne(x => x.LabRequest)
            .HasForeignKey(x => x.LabRequestId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new
        {
            x.MedicalRecordId,
            x.RequestedAt
        });
    }
}


public sealed class MedicationBatchConfiguration : IEntityTypeConfiguration<MedicationBatch>
{
    public void Configure(EntityTypeBuilder<MedicationBatch> builder)
    {
        // ==================== TABLE ====================

        builder.ToTable("MedicationBatches", table =>
        {
            table.HasCheckConstraint(
                "CK_MedicationBatches_Stock",
                "[Stock] >= 0");
        });

        // ==================== PRIMARY KEY ====================

        builder.HasKey(x => x.Id);

        // ==================== BATCH NUMBER ====================

        builder.Property(x => x.BatchNumber)
            .HasMaxLength(100);

        // ==================== EXPIRY DATE ====================

        builder.Property(x => x.ExpiryDate)
            .HasColumnType("date");

        // ==================== STOCK ====================

        builder.Property(x => x.Stock)
            .IsRequired();

        // ==================== RECEIVED AT ====================

        builder.Property(x => x.ReceivedAt)
            .IsRequired();

        // ==================== ROW VERSION ====================

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        // ==================== RELATIONSHIP ====================

        builder.HasOne(x => x.Medication)
            .WithMany(x => x.Batches)
            .HasForeignKey(x => x.MedicationId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==================== INDEX ====================

        // Hỗ trợ truy vấn thuốc theo hạn sử dụng.

        builder.HasIndex(x => new
        {
            x.MedicationId,
            x.ExpiryDate
        })
        .HasDatabaseName(
            "IX_MedicationBatches_MedicationId_ExpiryDate");

        builder.HasIndex(x => new
        {
            x.MedicationId,
            x.BatchNumber
        })
        .HasDatabaseName(
            "IX_MedicationBatches_MedicationId_BatchNumber");
    }
}


public sealed class MedicationStockDocumentLineBatchConfiguration : IEntityTypeConfiguration<MedicationStockDocumentLineBatch>
{
    public void Configure(
        EntityTypeBuilder<MedicationStockDocumentLineBatch> builder)
    {
        // ==================== TABLE ====================

        builder.ToTable(
            "MedicationStockDocumentLineBatches",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_MedicationStockDocumentLineBatches_Quantity",
                    "[Quantity] > 0");
            });

        // ==================== PRIMARY KEY ====================

        builder.HasKey(x => x.Id);

        // ==================== QUANTITY ====================

        builder.Property(x => x.Quantity)
            .IsRequired();

        // ==================== STOCK DOCUMENT LINE ====================

        builder.HasOne(x => x.StockDocumentLine)
            .WithMany(x => x.BatchAllocations)
            .HasForeignKey(x => x.MedicationStockDocumentLineId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==================== MEDICATION BATCH ====================

        builder.HasOne(x => x.MedicationBatch)
            .WithMany(x => x.StockDocumentLineBatches)
            .HasForeignKey(x => x.MedicationBatchId)
            .OnDelete(DeleteBehavior.Restrict);

        // ==================== UNIQUE INDEX ====================

        // Một lô chỉ xuất hiện một lần
        // trong cùng một dòng phiếu kho.

        builder.HasIndex(x => new
        {
            x.MedicationStockDocumentLineId,
            x.MedicationBatchId
        })
        .IsUnique()
        .HasDatabaseName(
            "UX_StockDocumentLineBatches_LineId_BatchId");
    }
}


public sealed class PrescriptionPreparationBatchConfiguration
    : IEntityTypeConfiguration<PrescriptionPreparationBatch>
{
    public void Configure(
        EntityTypeBuilder<PrescriptionPreparationBatch> b)
    {
        b.ToTable("PrescriptionPreparationBatches", table =>
        {
            table.HasCheckConstraint(
                "CK_PrescriptionPreparationBatches_Quantity",
                "[Quantity] > 0");
        });

        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasColumnName("PrescriptionPreparationBatchID");

        b.Property(x => x.Quantity)
            .IsRequired();

        b.HasOne(x => x.PreparationLine)
            .WithMany(x => x.BatchSelections)
            .HasForeignKey(x => x.PrescriptionPreparationLineId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.MedicationBatch)
            .WithMany()
            .HasForeignKey(x => x.MedicationBatchId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new
        {
            x.PrescriptionPreparationLineId,
            x.MedicationBatchId
        })
        .IsUnique()
        .HasDatabaseName(
            "UX_PreparationBatches_LineId_BatchId");
    }
}


public sealed class AccountOtpChallengeConfiguration
    : IEntityTypeConfiguration<AccountOtpChallenge>
{
    public void Configure(
        EntityTypeBuilder<AccountOtpChallenge> b)
    {
        // ==================== TABLE ====================

        b.ToTable("AccountOtpChallenges", table =>
        {
            table.HasCheckConstraint(
                "CK_AccountOtpChallenges_FailedAttempts",
                "[FailedAttempts] >= 0");

            table.HasCheckConstraint(
                "CK_AccountOtpChallenges_SendCount",
                "[SendCount] >= 0");

            table.HasCheckConstraint(
                "CK_AccountOtpChallenges_TokenVersion",
                "[TokenVersionAtIssue] >= 0");

            table.HasCheckConstraint(
                "CK_AccountOtpChallenges_Purpose",
                "[Purpose] IN (1, 2)");
        });

        // ==================== PRIMARY KEY ====================

        b.HasKey(x => x.Id);

        // ==================== USER RELATIONSHIP ====================

        b.HasOne(x => x.User)

            .WithMany(x => x.AccountOtpChallenges)

            .HasForeignKey(x => x.UserId)

            .OnDelete(DeleteBehavior.Cascade);

        // ==================== OTP PURPOSE ====================

        b.Property(x => x.Purpose)

            .HasConversion<int>()

            .IsRequired();

        // ==================== CHALLENGE ID ====================

        b.Property(x => x.ChallengeId)

            .IsRequired();

        b.HasIndex(x => x.ChallengeId)

            .IsUnique();

        // ==================== TARGET EMAIL ====================

        b.Property(x => x.TargetEmail)

            .HasMaxLength(100)

            .IsRequired();

        // ==================== OTP MAC ====================

        b.Property(x => x.OtpMac)

            .HasColumnType("binary(32)")

            .IsRequired();

        // ==================== TOKEN VERSION ====================

        b.Property(x => x.TokenVersionAtIssue)

            .IsRequired();

        // ==================== TIME ====================

        b.Property(x => x.CreatedAtUtc)

            .HasColumnType("datetime2")

            .IsRequired();

        b.Property(x => x.ExpiresAtUtc)

            .HasColumnType("datetime2")

            .IsRequired();

        b.Property(x => x.ConsumedAtUtc)

            .HasColumnType("datetime2")

            .IsRequired(false);

        b.Property(x => x.RevokedAtUtc)

            .HasColumnType("datetime2")

            .IsRequired(false);

        // ==================== FAILED ATTEMPTS ====================

        b.Property(x => x.FailedAttempts)

            .HasDefaultValue(0)

            .IsRequired();

        b.Property(x => x.AttemptWindowStartedAtUtc)

            .HasColumnType("datetime2")

            .IsRequired();

        // ==================== SEND LIMIT ====================

        b.Property(x => x.SendCount)

            .HasDefaultValue(0)

            .IsRequired();

        b.Property(x => x.SendWindowStartedAtUtc)

            .HasColumnType("datetime2")

            .IsRequired();

        b.Property(x => x.LastSentAtUtc)

            .HasColumnType("datetime2")

            .IsRequired();

        // ==================== CONCURRENCY ====================

        b.Property(x => x.RowVersion)

            .IsRowVersion();

        // ==================== INDEXES ====================

        // Mỗi User chỉ có một dòng OTP cho mỗi nghiệp vụ.
        // Gửi lại OTP sẽ cập nhật dòng hiện tại,
        // thay ChallengeId và OtpMac cũ.

        b.HasIndex(x => new
        {
            x.UserId,

            x.Purpose
        })
        .IsUnique();

        b.HasIndex(x => x.ExpiresAtUtc);
    }
}

public sealed class StaffProfileDetailsConfig : IEntityTypeConfiguration<StaffProfile>
{
    public void Configure(EntityTypeBuilder<StaffProfile> builder)
    {
        // ==================== ADDRESS ====================

        builder.Property(x => x.Address)
            .HasMaxLength(250)
            .IsRequired(false);

        // ==================== DEPARTMENT ====================

        builder.Property(x => x.Department)
            .HasMaxLength(100)
            .IsRequired(false);
    }
}

// =====================================================
// DOCTOR PROFESSIONAL INFORMATION
// =====================================================

public sealed class DoctorProfileDetailsConfig : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        // ==================== ADDRESS ====================

        builder.Property(x => x.Address)
            .HasMaxLength(250)
            .IsRequired(false);

        // ==================== QUALIFICATION ====================

        builder.Property(x => x.Qualification)
            .HasMaxLength(100)
            .IsRequired(false);

        // ==================== EXPERIENCE ====================

        builder.Property(x => x.YearsOfExperience)
            .IsRequired(false);

        // ==================== BIOGRAPHY ====================

        builder.Property(x => x.Biography)
            .HasMaxLength(2000)
            .IsRequired(false);

        // ==================== CHECK CONSTRAINT ====================

        builder.ToTable("Doctors", table =>
        {
            table.HasCheckConstraint(
                "CK_Doctors_YearsOfExperience",
                "[YearsOfExperience] IS NULL OR " +
                "[YearsOfExperience] >= 0");
        });
    }
}

public sealed class AppointmentBookingConfig : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.Property(x => x.Source)
            .HasConversion<int>()
            .HasDefaultValue(AppointmentSource.Unknown)
            .IsRequired();

        builder.ToTable("Appointments", table =>
        {
            table.HasCheckConstraint(
                "CK_Appointments_Source",
                "[Source] IN (0, 1, 2, 3)");
        });
    }
}

// ==================== DOCTOR CLINIC ROOM ====================

public sealed class DoctorClinicRoomConfig : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.Property(x => x.ClinicRoom)
            .HasMaxLength(100)
            .IsRequired(false);
    }
}

public sealed class ConsultationRoomConfig : IEntityTypeConfiguration<ConsultationRoom>
{
    public void Configure(
        EntityTypeBuilder<ConsultationRoom> builder)
    {
        builder.ToTable("ConsultationRooms");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.Code)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Location)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        // Không cho phép tạo trùng mã phòng.

        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasDatabaseName("UX_ConsultationRooms_Code");
    }
}

// =====================================================
// DOCTOR SCHEDULE - ROOM RELATIONSHIP
// =====================================================

public sealed class DoctorScheduleRoomConfig : IEntityTypeConfiguration<DoctorSchedule>
{
    public void Configure(
        EntityTypeBuilder<DoctorSchedule> builder)
    {
        builder.Property(x => x.ConsultationRoomId)
            .IsRequired(false);

        builder.HasOne(x => x.ConsultationRoom)

            .WithMany(x => x.DoctorSchedules)

            .HasForeignKey(x => x.ConsultationRoomId)

            .OnDelete(DeleteBehavior.Restrict);

        // Hỗ trợ truy vấn kiểm tra trùng phòng
        // theo thứ và khoảng thời gian.

        builder.HasIndex(x => new
        {
            x.ConsultationRoomId,

            x.DayOfWeek,

            x.IsActive,

            x.StartTime,

            x.EndTime
        })
        .HasDatabaseName("IX_DoctorSchedules_Room_Time");
    }
}

// =====================================================
// APPOINTMENT ROOM SNAPSHOT
// =====================================================

public sealed class AppointmentRoomSnapshotConfig : IEntityTypeConfiguration<Appointment>
{
    public void Configure(
        EntityTypeBuilder<Appointment> builder)
    {
        builder.Property(x => x.DoctorScheduleId)
            .IsRequired(false);

        builder.Property(x => x.ConsultationRoomId)
            .IsRequired(false);

        builder.Property(x => x.ClinicRoomSnapshot)
            .HasMaxLength(250)
            .IsRequired(false);

        // ==================== SCHEDULE ====================

        builder.HasOne(x => x.DoctorSchedule)

            .WithMany(x => x.Appointments)

            .HasForeignKey(x => x.DoctorScheduleId)

            .OnDelete(DeleteBehavior.Restrict);

        // ==================== ROOM ====================

        builder.HasOne(x => x.ConsultationRoom)

            .WithMany(x => x.Appointments)

            .HasForeignKey(x => x.ConsultationRoomId)

            .OnDelete(DeleteBehavior.Restrict);

        // Hỗ trợ kiểm tra lịch hẹn sử dụng cùng phòng.

        builder.HasIndex(x => new
        {
            x.ConsultationRoomId,

            x.AppointmentDate,

            x.Status
        })
        .HasDatabaseName("IX_Appointments_Room_Date_Status");
    }
}

// =====================================================
// APPOINTMENT ROOM HISTORY
// =====================================================

public sealed class AppointmentRoomHistoryConfig : IEntityTypeConfiguration<AppointmentRoomHistory>
{
    public void Configure(
        EntityTypeBuilder<AppointmentRoomHistory> builder)
    {
        builder.ToTable("AppointmentRoomHistories", table =>
        {
            table.HasCheckConstraint(
                "CK_AppointmentRoomHistories_ChangeType",
                "[ChangeType] IN (1, 2, 3)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.ClinicRoomSnapshot)
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(x => x.AppointmentDateUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(x => x.RecordedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(x => x.ChangeType)
            .HasConversion<int>()
            .IsRequired();

        // ==================== APPOINTMENT ====================

        builder.HasOne(x => x.Appointment)

            .WithMany(x => x.RoomHistories)

            .HasForeignKey(x => x.AppointmentId)

            .OnDelete(DeleteBehavior.Restrict);

        // ==================== SCHEDULE ====================

        builder.HasOne(x => x.DoctorSchedule)

            .WithMany()

            .HasForeignKey(x => x.DoctorScheduleId)

            .OnDelete(DeleteBehavior.Restrict);

        // ==================== ROOM ====================

        builder.HasOne(x => x.ConsultationRoom)

            .WithMany()

            .HasForeignKey(x => x.ConsultationRoomId)

            .OnDelete(DeleteBehavior.Restrict);

        // ==================== ACTOR ====================

        builder.HasOne(x => x.ChangedByUser)

            .WithMany()

            .HasForeignKey(x => x.ChangedByUserId)

            .OnDelete(DeleteBehavior.Restrict);

        // ==================== INDEX ====================

        builder.HasIndex(x => new
        {
            x.AppointmentId,

            x.RecordedAtUtc
        })
        .HasDatabaseName("IX_AppointmentRoomHistories_Appointment_Date");
    }
}

public sealed class DoctorScheduleActiveIndexConfig : IEntityTypeConfiguration<DoctorSchedule>
{
    public void Configure(EntityTypeBuilder<DoctorSchedule> builder)
    {
        builder.HasIndex(x => new
        {
            x.DoctorId,
            x.DayOfWeek,
            x.StartTime,
            x.EndTime
        })
        .IsUnique()
        .HasFilter("[IsActive] = 1");
    }
}

public sealed class DoctorScheduleNotificationConfig
    : IEntityTypeConfiguration<DoctorScheduleNotification>
{
    public void Configure(
        EntityTypeBuilder<DoctorScheduleNotification> builder)
    {
        builder.ToTable(
            "DoctorScheduleNotifications",
            table => table.HasCheckConstraint(
                "CK_DoctorScheduleNotifications_ReadStatus",
                "([IsRead] = 0 AND [ReadAtUtc] IS NULL) OR " +
                "([IsRead] = 1 AND [ReadAtUtc] IS NOT NULL)"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Message)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(x => x.ReadAtUtc)
            .HasColumnType("datetime2");

        builder.HasOne(x => x.DoctorUser)
            .WithMany()
            .HasForeignKey(x => x.DoctorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new
        {
            x.DoctorUserId,
            x.CreatedAtUtc
        })
        .HasDatabaseName(
            "IX_DoctorScheduleNotifications_DoctorUser_CreatedAt");

        builder.HasIndex(x => new
        {
            x.DoctorUserId,
            x.IsRead
        })
        .HasDatabaseName(
            "IX_DoctorScheduleNotifications_DoctorUser_IsRead");
    }
}

public sealed class UserNotificationConfig
    : IEntityTypeConfiguration<UserNotification>
{
    public void Configure(EntityTypeBuilder<UserNotification> builder)
    {
        builder.ToTable(
            "UserNotifications",
            table => table.HasCheckConstraint(
                "CK_UserNotifications_ReadStatus",
                "([IsRead] = 0 AND [ReadAtUtc] IS NULL) OR " +
                "([IsRead] = 1 AND [ReadAtUtc] IS NOT NULL)"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.SnapshotKey)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.Kind)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Title)
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(x => x.Message)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        builder.Property(x => x.TimeLabel)
            .HasMaxLength(100);

        builder.Property(x => x.TimeUtc)
            .HasColumnType("datetime2");

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(x => x.ReadAtUtc)
            .HasColumnType("datetime2");

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new
        {
            x.UserId,
            x.SnapshotKey
        })
        .IsUnique()
        .HasDatabaseName(
            "UX_UserNotifications_User_SnapshotKey");

        builder.HasIndex(x => new
        {
            x.UserId,
            x.CreatedAtUtc
        })
        .HasDatabaseName(
            "IX_UserNotifications_User_CreatedAt");

        builder.HasIndex(x => new
        {
            x.UserId,
            x.IsRead
        })
        .HasDatabaseName(
            "IX_UserNotifications_User_IsRead");
    }
}

public sealed class ChatMessageConfig : IEntityTypeConfiguration<ChatMessage>
{
    public void Configure(EntityTypeBuilder<ChatMessage> builder)
    {
        // ==================== TABLE ====================

        builder.ToTable(
            "ChatMessages",
            table =>
            {
                table.HasCheckConstraint(

                    "CK_ChatMessages_SenderRole",

                    "[SenderRole] IN (1, 2)");

                table.HasCheckConstraint(

                    "CK_ChatMessages_Content",

                    "LEN(LTRIM(RTRIM([Content]))) > 0");

                table.HasCheckConstraint(

                    "CK_ChatMessages_ReadStatus",

                    """
                    (
                        [IsRead] = 0
                        AND [ReadAtUtc] IS NULL
                        AND [ReadByUserId] IS NULL
                    )
                    OR
                    (
                        [IsRead] = 1
                        AND [ReadAtUtc] IS NOT NULL
                        AND [ReadByUserId] IS NOT NULL
                    )
                    """);
            });

        // ==================== PRIMARY KEY ====================

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        // ==================== PROPERTIES ====================

        builder.Property(x => x.PatientId)
            .IsRequired();

        builder.Property(x => x.SenderUserId)
            .IsRequired();

        builder.Property(x => x.SenderRole)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.Content)
            .HasMaxLength(2000)
            .IsUnicode(true)
            .IsRequired();

        builder.Property(x => x.SentAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(x => x.IsRead)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.ReadAtUtc)
            .HasColumnType("datetime2")
            .IsRequired(false);

        builder.Property(x => x.ReadByUserId)
            .IsRequired(false);

        // ==================== RELATIONSHIPS ====================

        builder.HasOne(x => x.Patient)

            .WithMany()

            .HasForeignKey(x => x.PatientId)

            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.SenderUser)

            .WithMany()

            .HasForeignKey(x => x.SenderUserId)

            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.ReadByUser)

            .WithMany()

            .HasForeignKey(x => x.ReadByUserId)

            .OnDelete(DeleteBehavior.NoAction);

        // ==================== INDEXES ====================

        // Tối ưu truy vấn lịch sử theo PatientId
        // và phân trang theo MessageId.

        builder.HasIndex(x => new
        {
            x.PatientId,

            x.Id
        })

            .HasDatabaseName(
                "IX_ChatMessages_PatientId_Id");

        // Tối ưu số tin chưa đọc của Patient
        // và toàn bộ Shared Inbox.

        builder.HasIndex(x => new
        {
            x.SenderRole,

            x.IsRead,

            x.PatientId
        })

            .HasDatabaseName(
                "IX_ChatMessages_SenderRole_IsRead_PatientId");
    }
}

public sealed class MedicationStocktakeConfiguration : IEntityTypeConfiguration<MedicationStocktake>
{
    public void Configure(EntityTypeBuilder<MedicationStocktake> builder)
    {
        builder.ToTable("MedicationStocktakes", table =>
        {
            table.HasCheckConstraint(
                "CK_MedicationStocktakes_SystemStock",
                "[SystemStock] >= 0");

            table.HasCheckConstraint(
                "CK_MedicationStocktakes_PhysicalStock",
                "[PhysicalStock] >= 0");

            table.HasCheckConstraint(
                "CK_MedicationStocktakes_Difference",
                "[Difference] = [PhysicalStock] - [SystemStock]");

            table.HasCheckConstraint(
                "CK_MedicationStocktakes_UnverifiedStock",
                "[UnverifiedStock] >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.Notes)
            .HasMaxLength(500);

        builder.Property(x => x.CountedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(x => x.RequestId)
            .IsRequired();

        builder.HasIndex(x => x.RequestId)
            .IsUnique()
            .HasDatabaseName("UX_MedicationStocktakes_RequestId");

        builder.HasIndex(x => new
        {
            x.MedicationId,
            x.CountedAtUtc
        });

        builder.HasOne(x => x.Medication)
            .WithMany()
            .HasForeignKey(x => x.MedicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CountedByUser)
            .WithMany()
            .HasForeignKey(x => x.CountedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Allocations)
            .WithOne(x => x.Stocktake)
            .HasForeignKey(x => x.StocktakeId)
            .OnDelete(DeleteBehavior.Restrict);

        
    }
}

public sealed class MedicationStocktakeAllocationConfiguration : IEntityTypeConfiguration<MedicationStocktakeAllocation>
{
    public void Configure(
        EntityTypeBuilder<MedicationStocktakeAllocation> builder)
    {
        builder.ToTable("MedicationStocktakeAllocations", table =>
        {
            table.HasCheckConstraint(
                "CK_MedicationStocktakeAllocations_Quantity",
                "[Quantity] > 0");

            table.HasCheckConstraint(
                "CK_MedicationStocktakeAllocations_DifferentBatches",
                "[SourceBatchId] <> [TargetBatchId]");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Quantity)
            .IsRequired();

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(x => x.RequestId)
            .IsRequired();

        builder.HasIndex(x => x.RequestId)
            .IsUnique()
            .HasDatabaseName(
                "UX_MedicationStocktakeAllocations_RequestId");

        builder.HasIndex(x => new
        {
            x.StocktakeId,
            x.CreatedAtUtc
        });

        builder.HasOne(x => x.Stocktake)
            .WithMany(x => x.Allocations)
            .HasForeignKey(x => x.StocktakeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SourceBatch)
            .WithMany()
            .HasForeignKey(x => x.SourceBatchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.TargetBatch)
            .WithMany()
            .HasForeignKey(x => x.TargetBatchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        
        builder.Property(x => x.Notes)
            .HasMaxLength(500);
    }
}

public class MedicationStocktakeBatchSnapshotConfiguration
    : IEntityTypeConfiguration<MedicationStocktakeBatchSnapshot>
{
    public void Configure(
        EntityTypeBuilder<MedicationStocktakeBatchSnapshot> builder)
    {
        builder.ToTable("MedicationStocktakeBatchSnapshots");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.StockAtCount)
            .IsRequired();

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "CK_MedicationStocktakeBatchSnapshots_StockAtCount",
                "[StockAtCount] >= 0");
        });

        builder.HasIndex(x => new
        {
            x.StocktakeId,
            x.SourceBatchId
        })
        .IsUnique();

        builder.HasOne(x => x.Stocktake)
            .WithMany(x => x.BatchSnapshots)
            .HasForeignKey(x => x.StocktakeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SourceBatch)
            .WithMany()
            .HasForeignKey(x => x.SourceBatchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}