using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Apya.Platform.Migrations
{
    /// <inheritdoc />
    public partial class Fix_TaskNumberUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AppTasks_TenantId_Number",
                table: "AppTasks");

            // Onarım (APL-1172, 12-11 kararı): tekil indeksten ÖNCE çakışmalar giderilir.
            // Silinmişler DAHİL her kurumda (host = TenantId NULL da bir grup) aynı numarayı
            // taşıyanlardan İLK oluşturulan numarasını korur; geri kalanlar ve numarasızlar
            // (Number <= 0) kurumun en büyük numarasından devam eden yeni numara alır,
            // oluşturulma sırasıyla. Geri alınamaz — Down yalnız indeksi eski hâline döndürür.
            migrationBuilder.Sql(@"
WITH ranked AS (
    SELECT Id, TenantId, Number, CreationTime,
           ROW_NUMBER() OVER (PARTITION BY TenantId, Number ORDER BY CreationTime, Id) AS Dup
    FROM AppTasks
), todo AS (
    SELECT Id, TenantId,
           ROW_NUMBER() OVER (PARTITION BY TenantId ORDER BY CreationTime, Id) AS Seq
    FROM ranked
    WHERE Number <= 0 OR Dup > 1
), maxes AS (
    SELECT TenantId, MAX(Number) AS MaxNumber FROM AppTasks GROUP BY TenantId
)
UPDATE t SET Number = COALESCE(m.MaxNumber, 0) + todo.Seq
FROM AppTasks t
JOIN todo ON todo.Id = t.Id
LEFT JOIN maxes m ON m.TenantId = t.TenantId OR (m.TenantId IS NULL AND t.TenantId IS NULL);");

            migrationBuilder.CreateIndex(
                name: "IX_AppTasks_TenantId_Number",
                table: "AppTasks",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "[Number] > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AppTasks_TenantId_Number",
                table: "AppTasks");

            migrationBuilder.CreateIndex(
                name: "IX_AppTasks_TenantId_Number",
                table: "AppTasks",
                columns: new[] { "TenantId", "Number" });
        }
    }
}
