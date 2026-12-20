using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hospital.Infrastructure.Persistence.Migrations;

public partial class BackfillLegacyMedicationBatches : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // =====================================================
        // VALIDATE EXISTING MEDICATION STOCK
        // =====================================================

        migrationBuilder.Sql(
            """
            IF EXISTS
            (
                SELECT 1
                FROM [dbo].[Medications]
                WHERE [Stock] < 0
                   OR [ReservedStock] < 0
                   OR [ReservedStock] > [Stock]
            )
            BEGIN
                THROW 51001,
                    N'Du lieu ton kho hien tai khong hop le.',
                    1;
            END;
            """);

        // =====================================================
        // BACKFILL LEGACY MEDICATION BATCHES
        // =====================================================

        // Không tạo mã lô giả.
        // Không tạo hạn sử dụng giả.
        // Không thay đổi Stock hoặc ReservedStock.
        //
        // Thuốc còn tồn kho nhưng chưa có dữ liệu lô
        // được chuyển thành một lô chưa xác minh.

        migrationBuilder.Sql(
            """
            INSERT INTO [dbo].[MedicationBatches]
            (
                [MedicationId],
                [BatchNumber],
                [ExpiryDate],
                [Stock],
                [ReceivedAt]
            )
            SELECT
                m.[MedicationID],
                NULL,
                NULL,
                m.[Stock],
                SYSUTCDATETIME()
            FROM [dbo].[Medications] AS m
            WHERE m.[Stock] > 0
              AND NOT EXISTS
              (
                  SELECT 1
                  FROM [dbo].[MedicationBatches] AS b
                  WHERE b.[MedicationId] = m.[MedicationID]
              );
            """);

        // =====================================================
        // CHECK STOCK CONSISTENCY
        // =====================================================

        // Tổng tồn kho của từng thuốc phải bằng
        // tổng tồn kho của tất cả các lô tương ứng.

        migrationBuilder.Sql(
            """
            IF EXISTS
            (
                SELECT 1
                FROM [dbo].[Medications] AS m
                OUTER APPLY
                (
                    SELECT
                        SUM(CAST(b.[Stock] AS BIGINT))
                            AS [TotalBatchStock]
                    FROM [dbo].[MedicationBatches] AS b
                    WHERE b.[MedicationId] = m.[MedicationID]
                ) AS s
                WHERE CAST(m.[Stock] AS BIGINT)
                      <> COALESCE(s.[TotalBatchStock], 0)
            )
            BEGIN
                THROW 51002,
                    N'Tong ton kho khong khop voi ton kho theo lo.',
                    1;
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Không tự động xóa dữ liệu lô thuốc.
        // Các lô có thể đã được xác minh hoặc sử dụng
        // trong những giao dịch nhập/xuất sau Migration.

        throw new System.NotSupportedException(
            "Không thể tự động rollback dữ liệu lô thuốc. " +
            "Cần sử dụng bản sao lưu Database phù hợp.");
    }
}