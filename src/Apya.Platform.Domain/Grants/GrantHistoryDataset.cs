using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Volo.Abp;

namespace Apya.Platform.Grants;

public record GrantHistoryRecordPeriod(
    string Label, bool CountsInTotal, decimal? AwardedAmount, string? SourceUrl,
    IReadOnlyDictionary<GrantHistoryApplicantType, int> Counts);

public record GrantHistoryRecord(
    string SourceKey, string Funder, string Name, bool IsActive, GrantHistoryEvidence Evidence, int EligibleTypes,
    bool IsSingleTypeRule, bool IsPartial, bool? RequiresPartnership, string? PartnershipNote,
    decimal? MinAmount, decimal? MaxAmount, bool AmountsObserved, string? Currency,
    int? CofinancingPercent, int? DurationMonths, string? SourceUrl, IReadOnlyList<GrantHistoryRecordPeriod> Periods);

/// <summary>
/// Hibe eşleştirme veri setini (JSON) okur. Kazanan kurumların adları ("örnekler") bilerek OKUNMAZ.
/// Tanınmayan tür kodu ya da eksik alan dosyayı bütünüyle reddettirir: yarım aktarım yanlış oran gösterirdi.
/// </summary>
public static partial class GrantHistoryDataset
{
    private static readonly Dictionary<string, GrantHistoryApplicantType> TypeCodes = new()
    {
        ["dernek"] = GrantHistoryApplicantType.Dernek,
        ["vakıf"] = GrantHistoryApplicantType.Vakif,
        ["federasyon_konfederasyon"] = GrantHistoryApplicantType.Federasyon,
        ["spor_kulübü"] = GrantHistoryApplicantType.SporKulubu,
        ["gençlik_kulübü_veya_grubu"] = GrantHistoryApplicantType.GenclikGrubu,
        ["tüzel_kişiliği_olmayan_grup"] = GrantHistoryApplicantType.TuzelKisiliksizGrup,
        ["STK_türü_belirsiz"] = GrantHistoryApplicantType.StkBelirsiz,
        ["üniversite_devlet"] = GrantHistoryApplicantType.DevletUniversitesi,
        ["üniversite_vakıf"] = GrantHistoryApplicantType.VakifUniversitesi,
        ["üniversite_türü_belirsiz"] = GrantHistoryApplicantType.UniversiteBelirsiz,
        ["okul_MEB_kurumu"] = GrantHistoryApplicantType.Okul,
        ["özel_öğretim_kurumu"] = GrantHistoryApplicantType.OzelOgretim,
        ["belediye_yerel_yönetim"] = GrantHistoryApplicantType.Belediye,
        ["şirket_belediye_iştiraki"] = GrantHistoryApplicantType.BelediyeSirketi,
        ["kamu_kurumu"] = GrantHistoryApplicantType.KamuKurumu,
        ["meslek_odası_borsa_birlik"] = GrantHistoryApplicantType.MeslekOdasi,
        ["sendika_işveren_örgütü"] = GrantHistoryApplicantType.Sendika,
        ["kooperatif_üretici_birliği"] = GrantHistoryApplicantType.Kooperatif,
        ["sosyal_girişim_iktisadi_işletme"] = GrantHistoryApplicantType.SosyalGirisim,
        ["şirket_KOBİ"] = GrantHistoryApplicantType.Kobi,
        ["şirket_ölçeği_belirsiz"] = GrantHistoryApplicantType.SirketBelirsiz,
        ["şirket_büyük"] = GrantHistoryApplicantType.BuyukSirket,
        ["araştırma_kurumu_teknopark"] = GrantHistoryApplicantType.ArastirmaKurumu,
        ["OSB_serbest_bölge"] = GrantHistoryApplicantType.Osb,
        ["gerçek_kişi"] = GrantHistoryApplicantType.GercekKisi,
        ["uluslararası_kuruluş_yabancı_STK"] = GrantHistoryApplicantType.UluslararasiKurulus,
        ["diğer_belirsiz"] = GrantHistoryApplicantType.Diger
    };

    public static (DateTime DatasetDate, List<GrantHistoryRecord> Records) Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var date = DateTime.ParseExact(
                root.GetProperty("meta").GetProperty("üretim_tarihi").GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var records = root.GetProperty("programlar").EnumerateArray()
                // Akreditasyon, statü gibi hibe olmayan kayıtlar eşleştirmeye girmez.
                .Where(p => Text(p, "eşleştirme_dışı") == null)
                .Select(ReadProgram).ToList();
            if (records.Count == 0 || records.Select(r => r.SourceKey).Distinct().Count() != records.Count)
            {
                throw new FormatException("Program listesi boş ya da aynı program iki kez geçiyor.");
            }
            return (date, records);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or FormatException
                                       or InvalidOperationException or ArgumentException)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantHistoryFileInvalid, innerException: ex)
                .WithData("Reason", ex.Message);
        }
    }

    public static string KeyOf(string funder, string name) => Convert.ToHexString(SHA256.HashData(
        Encoding.UTF8.GetBytes(GrantIssuerName.Normalize(funder) + "|" + GrantIssuerName.Normalize(name)))).ToLowerInvariant();

    private static GrantHistoryRecord ReadProgram(JsonElement p)
    {
        var funder = Text(p, "fon_veren") ?? throw new FormatException("fon_veren boş");
        var name = Text(p, "program") ?? throw new FormatException("program boş");
        var summary = p.GetProperty("özet");
        var currencyNote = Text(p, "para_birimi") ?? string.Empty;
        var currency = currencyNote.Length >= 3 && GrantCurrencies.IsSupported(currencyNote[..3]) ? currencyNote[..3] : null;
        var notes = p.GetProperty("diğer_parametreler").EnumerateArray().Select(n => n.GetString()).Append(currencyNote);

        return new GrantHistoryRecord(
            KeyOf(funder, name),
            Clip(funder, GrantHistoryConsts.MaxFunderLength)!,
            Clip(name, GrantHistoryConsts.MaxNameLength)!,
            Text(p, "durum") == "aktif",
            Text(summary, "kanıt_düzeyi")?[0] switch
            {
                'A' => GrantHistoryEvidence.TamListe,
                'B' => GrantHistoryEvidence.Istatistik,
                'C' => GrantHistoryEvidence.YalnizKural,
                'D' => GrantHistoryEvidence.Sinirli,
                _ => throw new FormatException("kanıt_düzeyi tanınmadı: " + name)
            },
            p.GetProperty("uygun").EnumerateArray().Aggregate(0, (mask, t) => mask | TypeOf(t.GetString()!).ToMaskBit()),
            summary.GetProperty("tek_tür_kuralı").GetBoolean(),
            summary.GetProperty("kısmi_tür").GetBoolean(),
            Text(p, "ortaklık_şartı") switch { "Evet" => true, "Hayır" => false, _ => null },
            Clip(Text(p, "ortaklık_notu"), GrantHistoryConsts.MaxPartnershipNoteLength),
            Number(p, "hibe_min"),
            Number(p, "hibe_max"),
            notes.Any(n => n?.Contains("gözlenen", StringComparison.OrdinalIgnoreCase) == true),
            currency,
            int.TryParse(Text(p, "eş_finansman"), NumberStyles.None, CultureInfo.InvariantCulture, out var share) && share <= 100
                ? share : null,
            MaxMonths(Text(p, "süre_ay")),
            FirstUrl(p),
            p.GetProperty("çağrılar").EnumerateArray().Select(c => ReadPeriod(c, currency)).ToList());
    }

    private static GrantHistoryRecordPeriod ReadPeriod(JsonElement c, string? currency)
    {
        // Dağılımı yayımlanmamış dönemde alan null ya da boş nesnedir.
        var counts = Pairs(c, "dağılım").ToDictionary(x => TypeOf(x.Name), x => x.Value.GetInt32());
        var amounts = Pairs(c, "tutar").Where(x => x.Value.ValueKind == JsonValueKind.Number)
            .ToDictionary(x => TypeOf(x.Name), x => x.Value.GetDecimal());
        var complete = currency != null && counts.Count > 0 && counts.Keys.All(t => amounts.GetValueOrDefault(t) > 0);

        return new GrantHistoryRecordPeriod(
            Clip(Text(c, "dönem"), GrantHistoryConsts.MaxPeriodLabelLength) ?? "—",
            c.GetProperty("toplama_dahil").GetBoolean(),
            complete ? counts.Keys.Sum(t => amounts[t]) : null,
            FirstUrl(c),
            counts);
    }

    private static IEnumerable<JsonProperty> Pairs(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object ? value.EnumerateObject() : [];

    private static GrantHistoryApplicantType TypeOf(string code) =>
        TypeCodes.TryGetValue(code, out var type) ? type : throw new FormatException("Tanınmayan tüzel kişilik türü: " + code);

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
        && value.GetString()!.Trim() is { Length: > 0 } text ? text : null;

    private static decimal? Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.GetDecimal() > 0
            ? value.GetDecimal() : null;

    private static string? FirstUrl(JsonElement element) => element.GetProperty("kaynaklar").EnumerateArray()
        .Select(u => u.GetString())
        .FirstOrDefault(u => u is { Length: <= GrantHistoryConsts.MaxUrlLength }
                             && Uri.TryCreate(u, UriKind.Absolute, out var uri)
                             && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp));

    /// <summary>Yalnız yalın değerler ("24", "3-24", "en fazla 24"): "ortalama 20" ya da açıklamalı değer kural değildir.</summary>
    private static int? MaxMonths(string? text) =>
        text != null && Months().Match(text) is { Success: true } match
            ? int.Parse(match.Groups["max"].Value, CultureInfo.InvariantCulture) : null;

    [GeneratedRegex(@"^(en fazla )?(\d+-)?(?<max>\d{1,3})$")]
    private static partial Regex Months();

    private static string? Clip(string? text, int max) => text?.Length > max ? text[..max] : text;
}
