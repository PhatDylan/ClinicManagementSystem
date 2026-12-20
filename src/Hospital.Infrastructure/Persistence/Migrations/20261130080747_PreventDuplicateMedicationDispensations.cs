using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hospital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PreventDuplicateMedicationDispensations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MedicationDispensations_PrescriptionDetailId",
                table: "MedicationDispensations");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationDispensations_PrescriptionDetailId",
                table: "MedicationDispensations",
                column: "PrescriptionDetailId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MedicationDispensations_PrescriptionDetailId",
                table: "MedicationDispensations");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationDispensations_PrescriptionDetailId",
                table: "MedicationDispensations",
                column: "PrescriptionDetailId");
        }
    }
}
