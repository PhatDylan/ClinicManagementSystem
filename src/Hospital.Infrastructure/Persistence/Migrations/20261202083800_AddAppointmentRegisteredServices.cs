using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hospital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAppointmentRegisteredServices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ServiceOrders_MedicalRecordId",
                table: "ServiceOrders");

            migrationBuilder.CreateTable(
                name: "AppointmentRegisteredServices",
                columns: table => new
                {
                    AppointmentRegisteredServiceID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AppointmentId = table.Column<int>(type: "int", nullable: false),
                    ServiceId = table.Column<int>(type: "int", nullable: false),
                    RegisteredAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppointmentRegisteredServices", x => x.AppointmentRegisteredServiceID);
                    table.ForeignKey(
                        name: "FK_AppointmentRegisteredServices_Appointments_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "Appointments",
                        principalColumn: "AppointmentID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AppointmentRegisteredServices_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "ServiceID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UX_ServiceOrders_ActiveRecordService",
                table: "ServiceOrders",
                columns: new[] { "MedicalRecordId", "ServiceId" },
                unique: true,
                filter: "[Status] <> 'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentRegisteredServices_AppointmentId_ServiceId",
                table: "AppointmentRegisteredServices",
                columns: new[] { "AppointmentId", "ServiceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentRegisteredServices_ServiceId",
                table: "AppointmentRegisteredServices",
                column: "ServiceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppointmentRegisteredServices");

            migrationBuilder.DropIndex(
                name: "UX_ServiceOrders_ActiveRecordService",
                table: "ServiceOrders");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceOrders_MedicalRecordId",
                table: "ServiceOrders",
                column: "MedicalRecordId");
        }
    }
}
