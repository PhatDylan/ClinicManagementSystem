using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hospital.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicationReservedStock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReservedStock",
                table: "Medications",
                type: "int",
                nullable: false,
                defaultValue: 0);


            migrationBuilder.Sql("""
            -- Không tự chuyển đổi đơn đang cấp phát một phần.
            IF EXISTS (
                SELECT 1
                FROM Prescriptions p
                WHERE p.Status = 'Confirmed'
                    AND EXISTS (
                    SELECT 1
                    FROM PrescriptionDetails d
                    JOIN MedicationDispensations md
                        ON md.PrescriptionDetailId = d.PrescriptionDetailID
                        WHERE d.PrescriptionId = p.PrescriptionID
                    )
                    AND EXISTS (
                        SELECT 1
                        FROM PrescriptionDetails d
                        WHERE d.PrescriptionId = p.PrescriptionID
                            AND NOT EXISTS (
                                SELECT 1
                                FROM MedicationDispensations md
                                WHERE md.PrescriptionDetailId = d.PrescriptionDetailID
                            )
                    )
            )
            BEGIN
                THROW 51001,
                    'Existing prescriptions are partially dispensed.', 1;
            END;

            -- Tổng hợp số lượng phải giữ cho các đơn
            -- Confirmed nhưng chưa cấp phát dòng nào.
            SELECT d.MedicationId,
            SUM(CONVERT(bigint, d.Quantity)) AS Quantity
            INTO #PendingReservations
            FROM PrescriptionDetails d
            INNER JOIN Prescriptions p
                ON p.PrescriptionID = d.PrescriptionId
                WHERE p.Status = 'Confirmed'
                    AND NOT EXISTS (
                        SELECT 1
                        FROM PrescriptionDetails d2
                        INNER JOIN MedicationDispensations md
                            ON md.PrescriptionDetailId = d2.PrescriptionDetailID
                            WHERE d2.PrescriptionId = p.PrescriptionID
                    )
                    GROUP BY d.MedicationId;

                    -- Nếu tồn vật lý không đủ để giữ cho các
                    -- đơn đang chờ, dừng migration.
                    -- Không tự ý sửa số lượng thuốc.
                    IF EXISTS (
                        SELECT 1
                        FROM #PendingReservations r
                        INNER JOIN Medications m
                            ON m.MedicationID = r.MedicationId
                            WHERE r.Quantity > m.Stock
                            OR r.Quantity > 2147483647
                    )
                    BEGIN
                        THROW 51002,
                            'Insufficient stock for existing reservations.', 1;
                    END;

                    -- Khởi tạo số lượng giữ chỗ.
                    UPDATE m
                    SET ReservedStock = CONVERT(int, r.Quantity)
                    FROM Medications m
                    INNER JOIN #PendingReservations r
                        ON r.MedicationId = m.MedicationID;

                DROP TABLE #PendingReservations;
            """);


            migrationBuilder.AddCheckConstraint(
                name: "CK_Medications_ReservedStock",
                table: "Medications",
                sql: "[ReservedStock] >= 0 AND [ReservedStock] <= [Stock]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Medications_ReservedStock",
                table: "Medications");

            migrationBuilder.DropColumn(
                name: "ReservedStock",
                table: "Medications");
        }
    }
}
