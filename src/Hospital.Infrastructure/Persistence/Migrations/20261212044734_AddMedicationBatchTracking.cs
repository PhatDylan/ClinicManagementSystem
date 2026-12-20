using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hospital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicationBatchTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PreparationVersion",
                table: "PrescriptionPreparationLines",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "UsableThrough",
                table: "PrescriptionPreparationLines",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MedicationBatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MedicationId = table.Column<int>(type: "int", nullable: false),
                    BatchNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Stock = table.Column<int>(type: "int", nullable: false),
                    ReceivedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicationBatches", x => x.Id);
                    table.CheckConstraint("CK_MedicationBatches_Stock", "[Stock] >= 0");
                    table.ForeignKey(
                        name: "FK_MedicationBatches_Medications_MedicationId",
                        column: x => x.MedicationId,
                        principalTable: "Medications",
                        principalColumn: "MedicationID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MedicationStockDocumentLineBatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MedicationStockDocumentLineId = table.Column<int>(type: "int", nullable: false),
                    MedicationBatchId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicationStockDocumentLineBatches", x => x.Id);
                    table.CheckConstraint("CK_MedicationStockDocumentLineBatches_Quantity", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_MedicationStockDocumentLineBatches_MedicationBatches_MedicationBatchId",
                        column: x => x.MedicationBatchId,
                        principalTable: "MedicationBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicationStockDocumentLineBatches_MedicationStockDocumentLines_MedicationStockDocumentLineId",
                        column: x => x.MedicationStockDocumentLineId,
                        principalTable: "MedicationStockDocumentLines",
                        principalColumn: "MedicationStockDocumentLineID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PrescriptionPreparationBatches",
                columns: table => new
                {
                    PrescriptionPreparationBatchID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PrescriptionPreparationLineId = table.Column<int>(type: "int", nullable: false),
                    MedicationBatchId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrescriptionPreparationBatches", x => x.PrescriptionPreparationBatchID);
                    table.CheckConstraint("CK_PrescriptionPreparationBatches_Quantity", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_PrescriptionPreparationBatches_MedicationBatches_MedicationBatchId",
                        column: x => x.MedicationBatchId,
                        principalTable: "MedicationBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrescriptionPreparationBatches_PrescriptionPreparationLines_PrescriptionPreparationLineId",
                        column: x => x.PrescriptionPreparationLineId,
                        principalTable: "PrescriptionPreparationLines",
                        principalColumn: "PrescriptionPreparationLineID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MedicationBatches_MedicationId_BatchNumber",
                table: "MedicationBatches",
                columns: new[] { "MedicationId", "BatchNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicationBatches_MedicationId_ExpiryDate",
                table: "MedicationBatches",
                columns: new[] { "MedicationId", "ExpiryDate" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicationStockDocumentLineBatches_MedicationBatchId",
                table: "MedicationStockDocumentLineBatches",
                column: "MedicationBatchId");

            migrationBuilder.CreateIndex(
                name: "UX_StockDocumentLineBatches_LineId_BatchId",
                table: "MedicationStockDocumentLineBatches",
                columns: new[] { "MedicationStockDocumentLineId", "MedicationBatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionPreparationBatches_MedicationBatchId",
                table: "PrescriptionPreparationBatches",
                column: "MedicationBatchId");

            migrationBuilder.CreateIndex(
                name: "UX_PreparationBatches_LineId_BatchId",
                table: "PrescriptionPreparationBatches",
                columns: new[] { "PrescriptionPreparationLineId", "MedicationBatchId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MedicationStockDocumentLineBatches");

            migrationBuilder.DropTable(
                name: "PrescriptionPreparationBatches");

            migrationBuilder.DropTable(
                name: "MedicationBatches");

            migrationBuilder.DropColumn(
                name: "PreparationVersion",
                table: "PrescriptionPreparationLines");

            migrationBuilder.DropColumn(
                name: "UsableThrough",
                table: "PrescriptionPreparationLines");
        }
    }
}
