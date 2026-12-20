using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hospital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddConsultationRoomSchedulingAndHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DoctorSchedules_DoctorId_DayOfWeek_StartTime_EndTime",
                table: "DoctorSchedules");

            migrationBuilder.AddColumn<int>(
                name: "ConsultationRoomId",
                table: "DoctorSchedules",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClinicRoomSnapshot",
                table: "Appointments",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ConsultationRoomId",
                table: "Appointments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DoctorScheduleId",
                table: "Appointments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ConsultationRooms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsultationRooms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppointmentRoomHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AppointmentId = table.Column<int>(type: "int", nullable: false),
                    DoctorScheduleId = table.Column<int>(type: "int", nullable: false),
                    ConsultationRoomId = table.Column<int>(type: "int", nullable: false),
                    ClinicRoomSnapshot = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    AppointmentDateUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangeType = table.Column<int>(type: "int", nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedByUserId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppointmentRoomHistories", x => x.Id);
                    table.CheckConstraint("CK_AppointmentRoomHistories_ChangeType", "[ChangeType] IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "FK_AppointmentRoomHistories_Appointments_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "Appointments",
                        principalColumn: "AppointmentID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AppointmentRoomHistories_ConsultationRooms_ConsultationRoomId",
                        column: x => x.ConsultationRoomId,
                        principalTable: "ConsultationRooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AppointmentRoomHistories_DoctorSchedules_DoctorScheduleId",
                        column: x => x.DoctorScheduleId,
                        principalTable: "DoctorSchedules",
                        principalColumn: "DoctorScheduleID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AppointmentRoomHistories_Users_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorSchedules_DoctorId_DayOfWeek_StartTime_EndTime",
                table: "DoctorSchedules",
                columns: new[] { "DoctorId", "DayOfWeek", "StartTime", "EndTime" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_DoctorSchedules_Room_Time",
                table: "DoctorSchedules",
                columns: new[] { "ConsultationRoomId", "DayOfWeek", "IsActive", "StartTime", "EndTime" });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_DoctorScheduleId",
                table: "Appointments",
                column: "DoctorScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_Room_Date_Status",
                table: "Appointments",
                columns: new[] { "ConsultationRoomId", "AppointmentDate", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentRoomHistories_Appointment_Date",
                table: "AppointmentRoomHistories",
                columns: new[] { "AppointmentId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentRoomHistories_ChangedByUserId",
                table: "AppointmentRoomHistories",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentRoomHistories_ConsultationRoomId",
                table: "AppointmentRoomHistories",
                column: "ConsultationRoomId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentRoomHistories_DoctorScheduleId",
                table: "AppointmentRoomHistories",
                column: "DoctorScheduleId");

            migrationBuilder.CreateIndex(
                name: "UX_ConsultationRooms_Code",
                table: "ConsultationRooms",
                column: "Code",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_ConsultationRooms_ConsultationRoomId",
                table: "Appointments",
                column: "ConsultationRoomId",
                principalTable: "ConsultationRooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_DoctorSchedules_DoctorScheduleId",
                table: "Appointments",
                column: "DoctorScheduleId",
                principalTable: "DoctorSchedules",
                principalColumn: "DoctorScheduleID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DoctorSchedules_ConsultationRooms_ConsultationRoomId",
                table: "DoctorSchedules",
                column: "ConsultationRoomId",
                principalTable: "ConsultationRooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_ConsultationRooms_ConsultationRoomId",
                table: "Appointments");

            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_DoctorSchedules_DoctorScheduleId",
                table: "Appointments");

            migrationBuilder.DropForeignKey(
                name: "FK_DoctorSchedules_ConsultationRooms_ConsultationRoomId",
                table: "DoctorSchedules");

            migrationBuilder.DropTable(
                name: "AppointmentRoomHistories");

            migrationBuilder.DropTable(
                name: "ConsultationRooms");

            migrationBuilder.DropIndex(
                name: "IX_DoctorSchedules_DoctorId_DayOfWeek_StartTime_EndTime",
                table: "DoctorSchedules");

            migrationBuilder.DropIndex(
                name: "IX_DoctorSchedules_Room_Time",
                table: "DoctorSchedules");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_DoctorScheduleId",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_Room_Date_Status",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "ConsultationRoomId",
                table: "DoctorSchedules");

            migrationBuilder.DropColumn(
                name: "ClinicRoomSnapshot",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "ConsultationRoomId",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "DoctorScheduleId",
                table: "Appointments");

            migrationBuilder.CreateIndex(
                name: "IX_DoctorSchedules_DoctorId_DayOfWeek_StartTime_EndTime",
                table: "DoctorSchedules",
                columns: new[] { "DoctorId", "DayOfWeek", "StartTime", "EndTime" },
                unique: true);
        }
    }
}
