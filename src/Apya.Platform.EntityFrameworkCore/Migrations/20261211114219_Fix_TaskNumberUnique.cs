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
    SELECT ""Id"", ""TenantId"", ""Number"", ""CreationTime"",
           ROW_NUMBER() OVER (PARTITION BY ""TenantId"", ""Number"" ORDER BY ""CreationTime"", ""Id"") AS dup
    FROM ""AppTasks""
), todo AS (
    SELECT ""Id"", ""TenantId"",
           ROW_NUMBER() OVER (PARTITION BY ""TenantId"" ORDER BY ""CreationTime"", ""Id"") AS seq
    FROM ranked
    WHERE ""Number"" <= 0 OR dup > 1
), maxes AS (
    SELECT ""TenantId"", MAX(""Number"") AS max_number FROM ""AppTasks"" GROUP BY ""TenantId""
)
UPDATE ""AppTasks"" t SET ""Number"" = COALESCE(m.max_number, 0) + todo.seq
FROM todo
LEFT JOIN maxes m ON m.""TenantId"" IS NOT DISTINCT FROM todo.""TenantId""
WHERE t.""Id"" = todo.""Id"";");

            migrationBuilder.CreateIndex(
                name: "IX_AppTasks_TenantId_Number",
                table: "AppTasks",
                columns: new[] { "TenantId", "Number" },
                unique: true,
                filter: "\"Number\" > 0");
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
