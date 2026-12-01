using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Apya.Platform.Grants;

/// <summary>
/// Eşleştirmenin konu sözlüğü: metin katlama ve STK tematik alanından program sektör etiketlerine köprü.
/// Programlar sektörü serbest metinle etiketler ("eğitim", "gençlik"), STK ise sabit tematik alan
/// listesinden seçer (<see cref="GrantThematicArea"/>); köprü olmadan iki taraf hiç karşılaşmaz.
/// Liste katalogdaki gerçek sektör etiketlerinden kuruldu (2026-12-01, kullanıcı onaylı).
/// </summary>
public static class GrantTopicVocabulary
{
    /// <summary>STK'nın programdaki bu sektör etiketiyle kendiliğinden eşleştiği değer.</summary>
    public const string CivilSociety = "sivil toplum";

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly Dictionary<GrantThematicArea, string[]> SectorsByArea = new()
    {
        [GrantThematicArea.Egitim] = new[] { "eğitim", "mesleki eğitim", "yetişkin eğitimi", "okul", "yükseköğretim" },
        [GrantThematicArea.KulturSanat] = new[] { "kültür ve sanat", "kültür", "sanat", "sinema", "yaratıcı endüstriler", "zanaat", "medya" },
        [GrantThematicArea.SosyalHizmetler] = new[] { "istihdam" },
        [GrantThematicArea.InsanHaklari] = new[] { "hukuk" },
        [GrantThematicArea.Cevre] = new[] { "çevre", "yenilenebilir enerji" },
        [GrantThematicArea.BilimTeknoloji] = new[] { "ar-ge", "araştırma", "teknoloji", "bilişim", "yazılım", "yüksek teknoloji", "ileri malzeme" },
        [GrantThematicArea.MeslekiDayanisma] = new[] { "mesleki eğitim" },
        [GrantThematicArea.SaglikSpor] = new[] { "sağlık" },
        [GrantThematicArea.SosyalGirisimcilik] = new[] { "girişimcilik", "sosyal girişim" },
        [GrantThematicArea.GenclikCocuk] = new[] { "gençlik" },
        [GrantThematicArea.Kalkinma] = new[] { "kırsal kalkınma", "tarım" }
    };

    /// <summary>
    /// Karşılaştırma anahtarı: Türkçe küçük harf, aksanlar katlanır ("YAZILIM", "yazılım" ve
    /// "yazilim" aynı anahtara düşer). Değişmez kültürle küçültmek "I"yı "i" yapar, "ı" ile eşleşmezdi.
    /// </summary>
    public static string Fold(string? value)
    {
        var lower = (value ?? string.Empty).Trim().ToLower(Turkish);
        var chars = lower.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            chars[i] = chars[i] switch
            {
                'ı' => 'i',
                'ş' => 's',
                'ğ' => 'g',
                'ç' => 'c',
                'ö' => 'o',
                'ü' => 'u',
                'â' => 'a',
                'î' => 'i',
                'û' => 'u',
                _ => chars[i]
            };
        }
        return new string(chars);
    }

    /// <summary>Tematik alan adının (enum adı) karşılık geldiği sektör etiketleri, katlanmış.</summary>
    public static IEnumerable<string> SectorsOf(string thematicAreaName)
        => System.Enum.TryParse<GrantThematicArea>(thematicAreaName, ignoreCase: true, out var area)
           && SectorsByArea.TryGetValue(area, out var sectors)
            ? sectors.Select(Fold)
            : Enumerable.Empty<string>();

    /// <summary>
    /// İki katlanmış terim eşleşiyor mu: birebir aynı ya da kısa olan uzun olanın içinde TAM KELİME
    /// olarak geçiyor ("sosyal girişimcilik" ⊃ "girişimcilik"). 4 harften kısa terim yalnız birebir
    /// eşleşir; "ar" gibi parçalar her şeye takılmasın.
    /// </summary>
    public static bool Matches(string a, string b)
    {
        if (a == b)
        {
            return true;
        }
        var (shorter, longer) = a.Length < b.Length ? (a, b) : (b, a);
        return shorter.Length >= 4 && (" " + longer + " ").Contains(" " + shorter + " ");
    }
}
