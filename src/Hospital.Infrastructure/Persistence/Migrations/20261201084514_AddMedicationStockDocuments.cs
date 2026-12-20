using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hospital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicationStockDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LowStockThreshold",
                table: "Medications",
                type: "int",
                nullable: false,
                defaultValue: 10);

            migrationBuilder.CreateTable(
                name: "MedicationStockDocuments",
                columns: table => new
                {
                    MedicationStockDocumentID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    PrescriptionId = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PostedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicationStockDocuments", x => x.MedicationStockDocumentID);
                    table.ForeignKey(
                        name: "FK_MedicationStockDocuments_Prescriptions_PrescriptionId",
                        column: x => x.PrescriptionId,
                        principalTable: "Prescriptions",
                        principalColumn: "PrescriptionID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicationStockDocuments_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MedicationStockDocumentLines",
                columns: table => new
                {
                    MedicationStockDocumentLineID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MedicationStockDocumentId = table.Column<int>(type: "int", nullable: false),
                    MedicationId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicationStockDocumentLines", x => x.MedicationStockDocumentLineID);
                    table.CheckConstraint("CK_StockDocumentLines_Quantity", "[Quantity] > 0");
                    table.CheckConstraint("CK_StockDocumentLines_UnitCost", "[UnitCost] IS NULL OR [UnitCost] >= 0");
                    table.ForeignKey(
                        name: "FK_MedicationStockDocumentLines_MedicationStockDocuments_MedicationStockDocumentId",
                        column: x => x.MedicationStockDocumentId,
                        principalTable: "MedicationStockDocuments",
                        principalColumn: "MedicationStockDocumentID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicationStockDocumentLines_Medications_MedicationId",
                        column: x => x.MedicationId,
                        principalTable: "Medications",
                        principalColumn: "MedicationID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Medications_LowStockThreshold",
                table: "Medications",
                sql: "[LowStockThreshold] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationStockDocumentLines_MedicationId",
                table: "MedicationStockDocumentLines",
                column: "MedicationId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationStockDocumentLines_MedicationStockDocumentId_MedicationId",
                table: "MedicationStockDocumentLines",
                columns: new[] { "MedicationStockDocumentId", "MedicationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicationStockDocuments_CreatedByUserId",
                table: "MedicationStockDocuments",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationStockDocuments_PrescriptionId",
                table: "MedicationStockDocuments",
                column: "PrescriptionId",
                unique: true,
                filter: "[PrescriptionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationStockDocuments_RequestId",
                table: "MedicationStockDocuments",
                column: "RequestId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MedicationStockDocumentLines");

            migrationBuilder.DropTable(
                name: "MedicationStockDocuments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Medications_LowStockThreshold",
                table: "Medications");

            migrationBuilder.DropColumn(
                name: "LowStockThreshold",
                table: "Medications");
        }
    }
}
