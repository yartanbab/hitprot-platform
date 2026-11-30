using System.Linq;
using Apya.Platform.Grants;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Apya.Platform.EntityFrameworkCore;

/// <summary>
/// Kayıt listesine çevrilen serbest metin tanımlarını (<see cref="FirmParameterCatalog.Replacements"/>)
/// önceden kurulmuş veritabanında BİR KEZ kullanımdan kaldırır; iki sağlayıcının
/// <c>Retire_FirmLongTextLists</c> migration'ı çağırır.
///
/// <para>Tohumlayıcı var olan tanıma dokunmaz: katalogda pasif işaretlenmeleri yalnız boş
/// veritabanına yeter. Kurumların eski metni silinmez; Kurumsal Veriler'de yeni listenin üstünde
/// "önceki kaydınız" olarak görünür. Yeni liste tanımları tohumdan gelir (DbMigrator).</para>
/// </summary>
public static class FirmParameterListRetirement
{
    public static void Apply(MigrationBuilder migrationBuilder) => SetActive(migrationBuilder, false);

    public static void Revert(MigrationBuilder migrationBuilder) => SetActive(migrationBuilder, true);

    private static void SetActive(MigrationBuilder migrationBuilder, bool active)
    {
        foreach (var id in FirmParameterCatalog.Replacements.Values.Distinct())
        {
            migrationBuilder.UpdateData(
                table: PlatformConsts.DbTablePrefix + "FirmParameterDefinitions",
                keyColumn: "Id",
                keyValue: id,
                column: "IsActive",
                value: active,
                schema: PlatformConsts.DbSchema);
        }
    }
}
