using System.Linq;
using Apya.Platform.Grants;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Apya.Platform.EntityFrameworkCore;

/// <summary>
/// Katalogda bir tanımın izinli kaynakları değişince (ör. kayıt listesinin belgeden okunabilmesi) önceden kurulmuş
/// veritabanını BİR KEZ günceller. Tohumlayıcı var olan tanıma dokunmaz; katalogdaki değişiklik yalnız boş
/// veritabanına yeter (bkz. <see cref="FirmParameterListRetirement"/>, aynı gerekçe).
///
/// <para>Satır numaraları ve kaynaklar her migration'da AÇIKÇA verilir: katalog sonradan değişirse eski migration'ın
/// anlamı değişmesin.</para>
/// </summary>
public static class FirmParameterSourceUpdate
{
    public static void Set(MigrationBuilder migrationBuilder, FirmParameterSource sources, params int[] catalogRows)
    {
        foreach (var id in catalogRows.Distinct().Select(FirmParameterCatalog.IdOf))
        {
            migrationBuilder.UpdateData(
                table: PlatformConsts.DbTablePrefix + "FirmParameterDefinitions",
                keyColumn: "Id",
                keyValue: id,
                column: "AllowedSources",
                value: (int)sources,
                schema: PlatformConsts.DbSchema);
        }
    }
}
