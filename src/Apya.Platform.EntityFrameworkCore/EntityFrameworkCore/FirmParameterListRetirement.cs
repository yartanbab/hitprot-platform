using System.Linq;
using Apya.Platform.Grants;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Apya.Platform.EntityFrameworkCore;

/// <summary>
/// Yeni biçime (kayıt listesi, katalogdan seçimli) çevrilen serbest metin tanımlarını önceden kurulmuş
/// veritabanında BİR KEZ kullanımdan kaldırır (bkz. <see cref="FirmParameterCatalog.Replacements"/>).
///
/// <para>Satır numaraları her migration'da AÇIKÇA verilir: <c>Replacements</c> sonradan büyür;
/// ondan okunsaydı eski migration'ın geri alınması (Down) sonradan eklenenleri de etkilerdi.</para>
///
/// <para>Tohumlayıcı var olan tanıma dokunmaz: katalogda pasif işaretlenmeleri yalnız boş
/// veritabanına yeter. Kurumların eski metni silinmez; Kurumsal Veriler'de yeni alanın üstünde
/// "önceki kaydınız" olarak görünür. Yeni tanımlar tohumdan gelir (DbMigrator).</para>
/// </summary>
public static class FirmParameterListRetirement
{
    public static void Apply(MigrationBuilder migrationBuilder, params int[] catalogRows)
        => SetActive(migrationBuilder, catalogRows, false);

    public static void Revert(MigrationBuilder migrationBuilder, params int[] catalogRows)
        => SetActive(migrationBuilder, catalogRows, true);

    private static void SetActive(MigrationBuilder migrationBuilder, int[] catalogRows, bool active)
    {
        foreach (var id in catalogRows.Distinct().Select(FirmParameterCatalog.IdOf))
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
