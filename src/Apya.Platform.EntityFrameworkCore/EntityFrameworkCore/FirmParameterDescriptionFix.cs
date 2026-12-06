using Apya.Platform.Grants;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Apya.Platform.EntityFrameworkCore;

/// <summary>
/// Kurulu veritabanında iki parametre açıklamasını düzeltir (2026-12-06 Kurumsal Veriler değerlendirmesi):
/// yıllık proje kapasitesi (23) ve uzmanlık alanları (24) eşleştirmede KULLANILMIYOR, ama açıklamaları
/// öneriyi etkilediklerini söylüyordu. Tohumlayıcı var olan tanıma dokunmaz; katalogdaki yeni metin yalnız
/// boş veritabanına gider (bkz. <see cref="FirmParameterSourceUpdate"/>, aynı gerekçe).
///
/// <para>Metin yalnız hâlâ ESKİ metinse değişir: host açıklamayı kendisi düzenlediyse dokunulmaz.
/// Metinler burada sabittir, katalogdan okunmaz: katalog sonradan değişirse migration'ın anlamı değişmesin.</para>
/// </summary>
public static class FirmParameterDescriptionFix
{
    /// <summary>Katalog satırı, eski ve yeni metin; testler katalogla uyumunu denetler.</summary>
    public static readonly (int Row, string Old, string New)[] Changes =
    {
        (23,
            "Bir yılda yürütebileceğiniz proje sayısı bilinirse kapasitenizi aşan sayıda fırsat önerilmez.",
            "Bir yılda yürütebileceğiniz proje sayısı, danışmanınızla başvuru takvimini planlarken kullanılır."),
        (24,
            "Ekibinizin uzmanlıkları, programın aradığı yetkinliklerle karşılaştırılır.",
            "Ekibinizin uzmanlıkları, başvurularda programın aradığı yetkinliklere sahip olduğunuzu göstermek için kullanılır.")
    };

    public static void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var (row, oldText, newText) in Changes)
        {
            Replace(migrationBuilder, row, oldText, newText);
        }
    }

    public static void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var (row, oldText, newText) in Changes)
        {
            Replace(migrationBuilder, row, newText, oldText);
        }
    }

    private static void Replace(MigrationBuilder migrationBuilder, int row, string from, string to)
    {
        migrationBuilder.UpdateData(
            table: PlatformConsts.DbTablePrefix + "FirmParameterDefinitions",
            keyColumns: new[] { "Id", "Description" },
            keyValues: new object[] { FirmParameterCatalog.IdOf(row), from },
            column: "Description",
            value: to,
            schema: PlatformConsts.DbSchema);
    }
}
