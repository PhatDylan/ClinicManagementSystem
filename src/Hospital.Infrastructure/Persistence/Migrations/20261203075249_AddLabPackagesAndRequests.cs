using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hospital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLabPackagesAndRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LabRequestId",
                table: "ServiceOrders",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LabPackages",
                columns: table => new
                {
                    LabPackageID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabPackages", x => x.LabPackageID);
                });

            migrationBuilder.CreateTable(
                name: "LabPackageItems",
                columns: table => new
                {
                    LabPackageItemID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LabPackageId = table.Column<int>(type: "int", nullable: false),
                    ServiceId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabPackageItems", x => x.LabPackageItemID);
                    table.ForeignKey(
                        name: "FK_LabPackageItems_LabPackages_LabPackageId",
                        column: x => x.LabPackageId,
                        principalTable: "LabPackages",
                        principalColumn: "LabPackageID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LabPackageItems_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "ServiceID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LabRequests",
                columns: table => new
                {
                    LabRequestID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequestKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MedicalRecordId = table.Column<int>(type: "int", nullable: false),
                    DoctorUserId = table.Column<int>(type: "int", nullable: false),
                    LabPackageId = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabRequests", x => x.LabRequestID);
                    table.ForeignKey(
                        name: "FK_LabRequests_LabPackages_LabPackageId",
                        column: x => x.LabPackageId,
                        principalTable: "LabPackages",
                        principalColumn: "LabPackageID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LabRequests_MedicalRecords_MedicalRecordId",
                        column: x => x.MedicalRecordId,
                        principalTable: "MedicalRecords",
                        principalColumn: "MedicalRecordID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LabRequests_Users_DoctorUserId",
                        column: x => x.DoctorUserId,
                        principalTable: "Users",
                        principalColumn: "UserID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceOrders_LabRequestId",
                table: "ServiceOrders",
                column: "LabRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_LabPackageItems_LabPackageId_ServiceId",
                table: "LabPackageItems",
                columns: new[] { "LabPackageId", "ServiceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LabPackageItems_ServiceId",
                table: "LabPackageItems",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_LabPackages_Name",
                table: "LabPackages",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LabRequests_DoctorUserId",
                table: "LabRequests",
                column: "DoctorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LabRequests_LabPackageId",
                table: "LabRequests",
                column: "LabPackageId");

            migrationBuilder.CreateIndex(
                name: "IX_LabRequests_MedicalRecordId_RequestedAt",
                table: "LabRequests",
                columns: new[] { "MedicalRecordId", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_LabRequests_RequestKey",
                table: "LabRequests",
                column: "RequestKey",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceOrders_LabRequests_LabRequestId",
                table: "ServiceOrders",
                column: "LabRequestId",
                principalTable: "LabRequests",
                principalColumn: "LabRequestID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ServiceOrders_LabRequests_LabRequestId",
                table: "ServiceOrders");

            migrationBuilder.DropTable(
                name: "LabPackageItems");

            migrationBuilder.DropTable(
                name: "LabRequests");

            migrationBuilder.DropTable(
                name: "LabPackages");

            migrationBuilder.DropIndex(
                name: "IX_ServiceOrders_LabRequestId",
                table: "ServiceOrders");

            migrationBuilder.DropColumn(
                name: "LabRequestId",
                table: "ServiceOrders");
        }
    }
}
