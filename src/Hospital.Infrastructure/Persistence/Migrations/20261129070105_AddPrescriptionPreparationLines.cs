using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hospital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPrescriptionPreparationLines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PrescriptionPreparationLines",
                columns: table => new
                {
                    PrescriptionPreparationLineID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PrescriptionDetailId = table.Column<int>(type: "int", nullable: false),
                    PharmacistUserId = table.Column<int>(type: "int", nullable: false),
                    PickedQuantity = table.Column<int>(type: "int", nullable: false),
                    IsVerified = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrescriptionPreparationLines", x => x.PrescriptionPreparationLineID);
                    table.CheckConstraint("CK_PrescriptionPreparationLines_Quantity", "[PickedQuantity] >= 0");
                    table.ForeignKey(
                        name: "FK_PrescriptionPreparationLines_PrescriptionDetails_PrescriptionDetailId",
                        column: x => x.PrescriptionDetailId,
                        principalTable: "PrescriptionDetails",
                        principalColumn: "PrescriptionDetailID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrescriptionPreparationLines_Users_PharmacistUserId",
                        column: x => x.PharmacistUserId,
                        principalTable: "Users",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionPreparationLines_PharmacistUserId",
                table: "PrescriptionPreparationLines",
                column: "PharmacistUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionPreparationLines_PrescriptionDetailId",
                table: "PrescriptionPreparationLines",
                column: "PrescriptionDetailId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PrescriptionPreparationLines");
        }
    }
}
