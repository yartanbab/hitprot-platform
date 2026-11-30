using System.Linq;
using Apya.Platform.Grants;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Apya.Platform.EntityFrameworkCore;

/// <summary>
/// Katalogdaki yardım metinlerini (nasıl doldurulur, örnek, kutu içi örnek) önceden kurulmuş
/// tanımlara BİR KEZ taşır; iki sağlayıcının <c>Add_FirmParameterHelp</c> migration'ı çağırır.
///
/// <para>Tohumlayıcı yalnız EKSİK tanım ekler, var olana dokunmaz: metinler canlıdaki tanımlara
/// başka yoldan gitmez. Tohumlayıcıya "boşsa doldur" yazılmadı, çünkü host'un bilerek boşalttığı
/// metin her DbMigrator koşusunda geri gelirdi. Boş veritabanında satır yoktur, güncelleme
/// hiçbir şey yapmaz; tanımlar metinleriyle birlikte tohumdan gelir.</para>
/// </summary>
public static class FirmParameterHelpBackfill
{
    public static void Apply(MigrationBuilder migrationBuilder)
    {
        var definitions = FirmParameterCatalog.Build()
            .Where(d => d.Guidance != null || d.Example != null || d.Placeholder != null);

        foreach (var definition in definitions)
        {
            migrationBuilder.UpdateData(
                table: PlatformConsts.DbTablePrefix + "FirmParameterDefinitions",
                keyColumn: "Id",
                keyValue: definition.Id,
                columns: new[] { "Guidance", "Example", "Placeholder" },
                values: new object?[] { definition.Guidance, definition.Example, definition.Placeholder },
                schema: PlatformConsts.DbSchema);
        }
    }
}
