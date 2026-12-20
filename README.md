# Clinic Management System — Code First (21 tables)

ASP.NET Core / EF Core 10 / SQL Server / DDD starter schema.

## What's inside

- `Hospital.Domain`: **21** C# entity types + enums (including 2 composite-key link tables).
- `Hospital.Application`: application-layer placeholder for later services/DTOs.
- `Hospital.Infrastructure`: DbContext, all 21 Fluent API mappings, fixed RBAC seed.
- `Hospital.Api`: minimal startup/health endpoint for EF tooling.
- Seed data: 6 Roles, **55 Permissions**, **90** RolePermission assignments. No default admin/password.

## Important: do not migrate against the old manually created HospitalDB tables

If your current `HospitalDB` already contains the old manual `Patients`, `Doctors`, etc., **back it up first**. Migrations are designed to create a NEW schema. The included connection string deliberately points to `HospitalDB_CodeFirst` to avoid clashing with your old database. Do not use `EnsureCreated()` together with EF Migrations.

## Requirements

- .NET 10 SDK, SQL Server, EF CLI (`dotnet tool install --global dotnet-ef --version 10.0.2`).
- Change `ConnectionStrings:HospitalDb` for your SQL Server instance.

## Commands (run from extracted folder, PowerShell or CMD)

```powershell
dotnet new sln -n HospitalManagement --format sln
dotnet sln HospitalManagement.sln add src/Hospital.Domain/Hospital.Domain.csproj
dotnet sln HospitalManagement.sln add src/Hospital.Application/Hospital.Application.csproj
dotnet sln HospitalManagement.sln add src/Hospital.Infrastructure/Hospital.Infrastructure.csproj
dotnet sln HospitalManagement.sln add src/Hospital.Api/Hospital.Api.csproj

dotnet restore
dotnet ef migrations add InitialCreate --project src/Hospital.Infrastructure --startup-project src/Hospital.Api --context HospitalDbContext --output-dir Persistence/Migrations
dotnet ef database update --project src/Hospital.Infrastructure --startup-project src/Hospital.Api --context HospitalDbContext
```

The `AddDoctorScheduleOverrides` migration creates the table required by appointment-slot lookup. For an EF-managed database, apply pending migrations with the command above. For an existing manually managed database, back it up and apply `src/Hospital.Infrastructure/Persistence/Migrations/AddDoctorScheduleOverrides.sql` to the configured `HospitalDb`.

`--format sln` is a .NET 10 solution-template option. If unsupported, run `dotnet new sln -n HospitalManagement` and use `HospitalManagement.slnx` with `dotnet sln HospitalManagement.slnx add ...`.

## Visual Studio Package Manager Console alternative

Set Default Project = `Hospital.Infrastructure` and Startup Project = `Hospital.Api`:

```powershell
Add-Migration InitialCreate -Project Hospital.Infrastructure -StartupProject Hospital.Api -Context HospitalDbContext -OutputDir Persistence/Migrations
Update-Database -Project Hospital.Infrastructure -StartupProject Hospital.Api -Context HospitalDbContext
```

## Model decisions / application rules (not automatically enforced by tables)

- `Users` does not seed default admin; bootstrap securely in application startup or admin command with BCrypt.
- `RolePermission` is the RBAC seed; authorization handlers still must check permissions, user account status and resource ownership (`Self`/`Assigned`).
- `Patients.UserId` nullable for walk-ins; unique when linked. Doctors have optional login accounts. StaffProfiles are for receptionist/technician/pharmacist; role assigned via UserRoles.
- `DoctorSchedules` holds recurring weekday+time slots; validate overlapping intervals in service code. Appointments use `DurationMinutes`; verify actual overlap and doctor availability transactionally.
- `LabResult` is 0..1 per `ServiceOrder` (MVP). Store text results; attachments require an extension.
- `InvoiceDetails` stores price snapshot and a generic optional `ReferenceId`; enforce reference type in business logic. **Invoice totals and Payments must be recalculated/validated transactionally**.
- `MedicationDispensation` points to a PrescriptionDetail. Inventory reduction **must** run atomically with dispensation creation using transaction + concurrency safeguards; simply adding the row does NOT decrease Stock.
- `Payments.Method` includes Cash and optional Online, but only Cash is mandatory. If you allow Online later, implement provider verification before marking paid.
- `LineTotal == Quantity * UnitPrice` is a DB CHECK but you must calculate it before saving entities.
- User/Patient/Doctor associations and `TechnicianUserId`/`PharmacistUserId` roles need application-level validation.
- Clinical/financial records should not be hard-deleted. Audit/history, authentication, authorization, DTO validation, API operations and Blazor are future layers, not implemented here.
- Monetary values are VND decimal(18,2), and timestamps are UTC by convention; convert for display.

## Database tables (21)

User, Role, Permission, UserRole, RolePermission, StaffProfile, Patient, Doctor, DoctorSchedule, Appointment, MedicalRecord, Service, ServiceOrder, LabResult, Medication, Prescription, PrescriptionDetail, MedicationDispensation, Invoice, InvoiceDetail, Payment
