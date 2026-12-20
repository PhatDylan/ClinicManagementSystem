using Hospital.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Persistence;

public static class RbacSeed
{
    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>().HasData(new Role { Id = 1, RoleName = "Admin", Description = "Admin" });
        modelBuilder.Entity<Role>().HasData(new Role { Id = 2, RoleName = "Receptionist", Description = "Receptionist" });
        modelBuilder.Entity<Role>().HasData(new Role { Id = 3, RoleName = "Doctor", Description = "Doctor" });
        modelBuilder.Entity<Role>().HasData(new Role { Id = 4, RoleName = "Technician", Description = "Technician" });
        modelBuilder.Entity<Role>().HasData(new Role { Id = 5, RoleName = "Pharmacist", Description = "Pharmacist" });
        modelBuilder.Entity<Role>().HasData(new Role { Id = 6, RoleName = "Patient", Description = "Patient" });

        
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 1, PermissionName = "users.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 2, PermissionName = "users.create" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 3, PermissionName = "users.update" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 4, PermissionName = "users.lock" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 5, PermissionName = "users.assign_role" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 6, PermissionName = "roles.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 7, PermissionName = "permissions.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 8, PermissionName = "roles.manage_permissions" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 9, PermissionName = "patients.read_basic" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 10, PermissionName = "patients.create" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 11, PermissionName = "patients.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 12, PermissionName = "patients.update" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 13, PermissionName = "doctors.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 14, PermissionName = "doctors.create" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 15, PermissionName = "doctors.update" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 16, PermissionName = "doctors.deactivate" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 17, PermissionName = "schedules.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 18, PermissionName = "schedules.manage" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 19, PermissionName = "appointments.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 20, PermissionName = "appointments.create" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 21, PermissionName = "appointments.update" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 22, PermissionName = "appointments.confirm" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 23, PermissionName = "appointments.checkin" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 24, PermissionName = "appointments.cancel" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 25, PermissionName = "appointments.start" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 26, PermissionName = "appointments.complete" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 27, PermissionName = "medicalrecords.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 28, PermissionName = "medicalrecords.create" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 29, PermissionName = "medicalrecords.update" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 30, PermissionName = "medicalrecords.complete" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 31, PermissionName = "services.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 32, PermissionName = "services.manage" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 33, PermissionName = "serviceorders.create" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 34, PermissionName = "serviceorders.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 35, PermissionName = "labresults.create" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 36, PermissionName = "labresults.update" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 37, PermissionName = "labresults.confirm" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 38, PermissionName = "labresults.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 39, PermissionName = "medications.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 40, PermissionName = "medications.manage" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 41, PermissionName = "medications.adjust_stock" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 42, PermissionName = "prescriptions.create" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 43, PermissionName = "prescriptions.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 44, PermissionName = "prescriptions.update" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 45, PermissionName = "prescriptions.confirm" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 46, PermissionName = "dispensations.create" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 47, PermissionName = "dispensations.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 48, PermissionName = "invoices.create" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 49, PermissionName = "invoices.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 50, PermissionName = "invoices.update" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 51, PermissionName = "payments.collect_cash" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 52, PermissionName = "payments.read" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 53, PermissionName = "reports.appointments" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 54, PermissionName = "reports.revenue" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 55, PermissionName = "reports.medications" });
        modelBuilder.Entity<Permission>().HasData(new Permission { Id = 56, PermissionName = "chat.read"}, new Permission { Id = 57, PermissionName = "chat.send"});

        
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 1 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 2 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 3 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 4 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 5 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 6 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 7 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 8 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 9 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 9 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 10 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 11 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 11 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 12 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 12 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 13 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 13 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 13 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 13 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 14 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 15 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 16 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 17 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 17 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 17 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 17 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 18 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 18 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 19 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 19 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 19 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 19 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 20 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 20 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 21 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 21 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 22 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 23 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 24 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 24 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 25 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 26 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 27 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 27 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 28 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 29 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 30 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 31 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 31 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 31 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 4, PermissionId = 31 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 31 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 32 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 33 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 34 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 4, PermissionId = 34 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 34 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 4, PermissionId = 35 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 4, PermissionId = 36 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 4, PermissionId = 37 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 38 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 4, PermissionId = 38 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 38 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 39 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 39 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 5, PermissionId = 39 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 40 });
        // modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 5, PermissionId = 41 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 42 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 43 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 5, PermissionId = 43 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 43 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 44 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 3, PermissionId = 45 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 5, PermissionId = 46 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 5, PermissionId = 47 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 47 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 48 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 49 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 49 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 49 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 50 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 51 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 52 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 52 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 52 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 53 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 54 });
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 1, PermissionId = 55 });
        // modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 5, PermissionId = 55 });
        // ==================== RECEPTIONIST ====================
        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 2, PermissionId = 56 }, new RolePermission { RoleId = 2, PermissionId = 57 });

        // ==================== PATIENT ====================

        modelBuilder.Entity<RolePermission>().HasData(new RolePermission { RoleId = 6, PermissionId = 56 }, new RolePermission { RoleId = 6, PermissionId = 57 });
        
    }
}
