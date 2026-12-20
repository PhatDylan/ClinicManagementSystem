using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hospital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFollowUpEmailReminder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FollowUpReminderEmailAttempts",
                table: "Appointments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "FollowUpReminderEmailLastAttemptAt",
                table: "Appointments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FollowUpReminderEmailSentAt",
                table: "Appointments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FollowUpReminderReadAt",
                table: "Appointments",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FollowUpReminderEmailAttempts",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "FollowUpReminderEmailLastAttemptAt",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "FollowUpReminderEmailSentAt",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "FollowUpReminderReadAt",
                table: "Appointments");
        }
    }
}
