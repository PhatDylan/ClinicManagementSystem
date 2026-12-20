using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hospital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserDoctorUniqueConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "IX_Users_Username",
                table: "Users",
                newName: "UX_Users_Username");

            migrationBuilder.RenameIndex(
                name: "IX_Doctors_UserId",
                table: "Doctors",
                newName: "UX_Doctors_UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "UX_Users_Username",
                table: "Users",
                newName: "IX_Users_Username");

            migrationBuilder.RenameIndex(
                name: "UX_Doctors_UserId",
                table: "Doctors",
                newName: "IX_Doctors_UserId");
        }
    }
}
