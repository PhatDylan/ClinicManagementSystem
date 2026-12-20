using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hospital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicationStocktake : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MedicationStocktakes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MedicationId = table.Column<int>(type: "int", nullable: false),
                    SystemStock = table.Column<int>(type: "int", nullable: false),
                    PhysicalStock = table.Column<int>(type: "int", nullable: false),
                    Difference = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CountedByUserId = table.Column<int>(type: "int", nullable: false),
                    CountedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UnverifiedStock = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicationStocktakes", x => x.Id);
                    table.CheckConstraint("CK_MedicationStocktakes_Difference", "[Difference] = [PhysicalStock] - [SystemStock]");
                    table.CheckConstraint("CK_MedicationStocktakes_PhysicalStock", "[PhysicalStock] >= 0");
                    table.CheckConstraint("CK_MedicationStocktakes_SystemStock", "[SystemStock] >= 0");
                    table.CheckConstraint("CK_MedicationStocktakes_UnverifiedStock", "[UnverifiedStock] >= 0");
                    table.ForeignKey(
                        name: "FK_MedicationStocktakes_Medications_MedicationId",
                        column: x => x.MedicationId,
                        principalTable: "Medications",
                        principalColumn: "MedicationID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicationStocktakes_Users_CountedByUserId",
                        column: x => x.CountedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MedicationStocktakeAllocations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StocktakeId = table.Column<int>(type: "int", nullable: false),
                    SourceBatchId = table.Column<int>(type: "int", nullable: false),
                    TargetBatchId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicationStocktakeAllocations", x => x.Id);
                    table.CheckConstraint("CK_MedicationStocktakeAllocations_DifferentBatches", "[SourceBatchId] <> [TargetBatchId]");
                    table.CheckConstraint("CK_MedicationStocktakeAllocations_Quantity", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_MedicationStocktakeAllocations_MedicationBatches_SourceBatchId",
                        column: x => x.SourceBatchId,
                        principalTable: "MedicationBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicationStocktakeAllocations_MedicationBatches_TargetBatchId",
                        column: x => x.TargetBatchId,
                        principalTable: "MedicationBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicationStocktakeAllocations_MedicationStocktakes_StocktakeId",
                        column: x => x.StocktakeId,
                        principalTable: "MedicationStocktakes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicationStocktakeAllocations_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MedicationStocktakeBatchSnapshots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StocktakeId = table.Column<int>(type: "int", nullable: false),
                    SourceBatchId = table.Column<int>(type: "int", nullable: false),
                    StockAtCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicationStocktakeBatchSnapshots", x => x.Id);
                    table.CheckConstraint("CK_MedicationStocktakeBatchSnapshots_StockAtCount", "[StockAtCount] >= 0");
                    table.ForeignKey(
                        name: "FK_MedicationStocktakeBatchSnapshots_MedicationBatches_SourceBatchId",
                        column: x => x.SourceBatchId,
                        principalTable: "MedicationBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MedicationStocktakeBatchSnapshots_MedicationStocktakes_StocktakeId",
                        column: x => x.StocktakeId,
                        principalTable: "MedicationStocktakes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MedicationStocktakeAllocations_CreatedByUserId",
                table: "MedicationStocktakeAllocations",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationStocktakeAllocations_SourceBatchId",
                table: "MedicationStocktakeAllocations",
                column: "SourceBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationStocktakeAllocations_StocktakeId_CreatedAtUtc",
                table: "MedicationStocktakeAllocations",
                columns: new[] { "StocktakeId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicationStocktakeAllocations_TargetBatchId",
                table: "MedicationStocktakeAllocations",
                column: "TargetBatchId");

            migrationBuilder.CreateIndex(
                name: "UX_MedicationStocktakeAllocations_RequestId",
                table: "MedicationStocktakeAllocations",
                column: "RequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicationStocktakeBatchSnapshots_SourceBatchId",
                table: "MedicationStocktakeBatchSnapshots",
                column: "SourceBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationStocktakeBatchSnapshots_StocktakeId_SourceBatchId",
                table: "MedicationStocktakeBatchSnapshots",
                columns: new[] { "StocktakeId", "SourceBatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicationStocktakes_CountedByUserId",
                table: "MedicationStocktakes",
                column: "CountedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MedicationStocktakes_MedicationId_CountedAtUtc",
                table: "MedicationStocktakes",
                columns: new[] { "MedicationId", "CountedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_MedicationStocktakes_RequestId",
                table: "MedicationStocktakes",
                column: "RequestId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MedicationStocktakeAllocations");

            migrationBuilder.DropTable(
                name: "MedicationStocktakeBatchSnapshots");

            migrationBuilder.DropTable(
                name: "MedicationStocktakes");
        }
    }
}
