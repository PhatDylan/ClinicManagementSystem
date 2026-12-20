using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hospital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFollowUpAppointments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                table: "Appointments",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CheckedInAt",
                table: "Appointments",
                type: "datetime2(0)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FollowUpConfirmedAt",
                table: "Appointments",
                type: "datetime2(0)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FollowUpConfirmedByUserId",
                table: "Appointments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FollowUpNotes",
                table: "Appointments",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "FollowUpProposedDate",
                table: "Appointments",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FollowUpReminderSentAt",
                table: "Appointments",
                type: "datetime2(0)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FollowUpRequestedAt",
                table: "Appointments",
                type: "datetime2(0)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsFreeFollowUp",
                table: "Appointments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PreviousMedicalRecordId",
                table: "Appointments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_FollowUp_Status_ProposedDate",
                table: "Appointments",
                columns: new[] { "Status", "FollowUpProposedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_FollowUpConfirmedByUserId",
                table: "Appointments",
                column: "FollowUpConfirmedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_Status_AppointmentDate",
                table: "Appointments",
                columns: new[] { "Status", "AppointmentDate" });

            migrationBuilder.CreateIndex(
                name: "UX_Appointments_PreviousMedicalRecordId",
                table: "Appointments",
                column: "PreviousMedicalRecordId",
                unique: true,
                filter: "[PreviousMedicalRecordId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_MedicalRecords_PreviousMedicalRecordId",
                table: "Appointments",
                column: "PreviousMedicalRecordId",
                principalTable: "MedicalRecords",
                principalColumn: "MedicalRecordID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_Users_FollowUpConfirmedByUserId",
                table: "Appointments",
                column: "FollowUpConfirmedByUserId",
                principalTable: "Users",
                principalColumn: "UserID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_MedicalRecords_PreviousMedicalRecordId",
                table: "Appointments");

            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_Users_FollowUpConfirmedByUserId",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_FollowUp_Status_ProposedDate",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_FollowUpConfirmedByUserId",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_Status_AppointmentDate",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "UX_Appointments_PreviousMedicalRecordId",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "CancellationReason",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "CheckedInAt",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "FollowUpConfirmedAt",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "FollowUpConfirmedByUserId",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "FollowUpNotes",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "FollowUpProposedDate",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "FollowUpReminderSentAt",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "FollowUpRequestedAt",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "IsFreeFollowUp",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "PreviousMedicalRecordId",
                table: "Appointments");
        }
    }
}
