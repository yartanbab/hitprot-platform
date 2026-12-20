using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Timing;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Grants;

/// <summary>
/// Program geçmişi: veri seti sürümlü aktarılır, katalogla insan onayıyla eşlenir, firmaya yalnız yeterli
/// veride ve kurum adı olmadan gösterilir; künyenin yalnız BOŞ alanına öneri üretir.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantHistory_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..6];
    private readonly IGrantHistoryAppService _history;
    private readonly IRepository<Grant, Guid> _grants;
    private readonly ICurrentTenant _currentTenant;

    public GrantHistory_Tests()
    {
        _history = GetRequiredService<IGrantHistoryAppService>();
        _grants = GetRequiredService<IRepository<Grant, Guid>>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    private static JsonObject Period(string label, object counts, object amounts, bool counted = true) => new()
    {
        ["dönem"] = label,
        ["toplama_dahil"] = counted,
        ["dağılım"] = JsonSerializer.SerializeToNode(counts),
        ["tutar"] = JsonSerializer.SerializeToNode(amounts),
        ["örnekler"] = new JsonArray(new JsonObject { ["ad"] = "Adı Saklanmayacak Derneği" }),
        ["kaynaklar"] = new JsonArray("https://kaynak.example/liste.pdf")
    };

    private JsonObject Program(string name, params JsonObject[] periods) => new()
    {
        ["fon_veren"] = "Fon Veren " + _suffix,
        ["program"] = name,
        ["durum"] = "aktif",
        ["uygun"] = new JsonArray("dernek", "vakıf", "üniversite_devlet"),
        ["ortaklık_şartı"] = "Evet",
        ["ortaklık_notu"] = "En az 2 kuruluş",
        ["hibe_min"] = 10000,
        ["hibe_max"] = 60000,
        ["para_birimi"] = "EUR",
        ["eş_finansman"] = "20",
        ["süre_ay"] = "3-24",
        ["diğer_parametreler"] = new JsonArray(),
        ["kaynaklar"] = new JsonArray("https://kaynak.example/rehber"),
        ["özet"] = new JsonObject { ["kanıt_düzeyi"] = "A – tam liste", ["tek_tür_kuralı"] = false, ["kısmi_tür"] = false },
        ["çağrılar"] = new JsonArray(periods.Cast<JsonNode>().ToArray())
    };

    private static JsonObject Youth() => Period("2025 R1", new { dernek = 15, vakıf = 5 }, new { dernek = 450000, vakıf = 150000 });

    private Task<GrantHistoryImportDto> ImportAsync(params JsonObject[] programs) => _history.ImportAsync(new ImportGrantHistoryInput
    {
        FileName = "veri.json",
        Json = new JsonObject
        {
            ["meta"] = new JsonObject { ["üretim_tarihi"] = "2026-12-19" },
            ["programlar"] = new JsonArray(programs.Cast<JsonNode>().ToArray())
        }.ToJsonString()
    });

    private Task<Grant> CreateGrantAsync(string name) =>
        _grants.InsertAsync(new Grant(Guid.NewGuid(), name, "Fon Veren " + _suffix, 0m, minMatchScore: 0), autoSave: true);

    private async Task<Guid> FindIdAsync(string name) => (await _history.GetBoardAsync()).Programs.Single(p => p.Name == name).Id;

    [Fact]
    public async Task Yeni_surum_eslemeyi_korur_ve_donemleri_iki_kez_saymaz()
    {
        var name = "Gençlik Hareketliliği " + _suffix;
        await ImportAsync(Program(name, Youth()), Program("Eski Program " + _suffix));
        var grant = await CreateGrantAsync(name);
        await _history.LinkAsync(grant.Id, await FindIdAsync(name));

        var second = await ImportAsync(
            Program(name, Youth(), Period("2026 R1", new { dernek = 10 }, new { }),
                Period("2025-2026 kümülatif", new { dernek = 25 }, new { }, counted: false)),
            Program("Yeni Program " + _suffix));

        second.AddedCount.ShouldBe(1);
        second.RemovedCount.ShouldBe(1);
        var summary = (await _history.FindForProgramAsync(grant.Id))!.Summary;
        summary.WinnerCount.ShouldBe(30, "kümülatif satır toplama katılmaz");
        (summary.FirstYear, summary.LastYear).ShouldBe((2025, 2026));
        summary.AverageAmount.ShouldBe(30000m, "tutarı olmayan dönem ortalamayı düşürmez");
        summary.Shares.Select(s => (s.Group, s.Percent)).ShouldBe([("Dernek", 83), ("Vakif", 17)]);
    }

    [Fact]
    public async Task Ayni_ya_da_bozuk_dosya_hicbir_seyi_degistirmez()
    {
        var name = "Sağlam Program " + _suffix;
        await ImportAsync(Program(name, Youth()));

        (await Should.ThrowAsync<BusinessException>(() => ImportAsync(Program(name, Youth()))))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantHistoryFileUnchanged);
        (await Should.ThrowAsync<BusinessException>(() => ImportAsync(Program(name, Period("2026", new { uzaylı = 3 }, new { })))))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantHistoryFileInvalid);

        (await _history.GetBoardAsync()).Programs.Single(p => p.Name == name).WinnerCount.ShouldBe(20);
    }

    [Fact]
    public async Task Oneri_yalniz_bos_alana_yazilir_ve_reddedilen_geri_gelmez()
    {
        var name = "Öneri Programı " + _suffix;
        await ImportAsync(Program(name, Youth()));
        var grant = await CreateGrantAsync(name);
        grant.ProjectDurationMonths = 12;
        await _grants.UpdateAsync(grant, autoSave: true);
        await _history.LinkAsync(grant.Id, await FindIdAsync(name));

        (await _history.FindForProgramAsync(grant.Id))!.Suggestions.Select(s => s.Field).ShouldBe([
            GrantHistoryField.MinAmount, GrantHistoryField.MaxAmount, GrantHistoryField.SupportRate,
            GrantHistoryField.Consortium, GrantHistoryField.ApplicantTypes, GrantHistoryField.ExternalApplicantTypes
        ]);

        await _history.ApplySuggestionAsync(grant.Id, GrantHistoryField.MaxAmount);
        await _history.ApplySuggestionAsync(grant.Id, GrantHistoryField.SupportRate);
        await _history.ApplySuggestionAsync(grant.Id, GrantHistoryField.ApplicantTypes);
        await _history.ApplySuggestionAsync(grant.Id, GrantHistoryField.ProjectDuration);
        await _history.DismissSuggestionAsync(grant.Id, GrantHistoryField.Consortium);

        var saved = await _grants.GetAsync(grant.Id);
        saved.MaxAmount.ShouldBe(60000m);
        saved.Currency.ShouldBe("EUR");
        saved.SupportRatePercent.ShouldBe(80);
        saved.EligibleApplicantTypes.ShouldBe(OrganizationType.Dernek.ToMaskBit() | OrganizationType.Vakif.ToMaskBit());
        saved.ProjectDurationMonths.ShouldBe(12, "dolu alana dokunulmaz");
        saved.RequiresConsortium.ShouldBeFalse();
        (await _history.FindForProgramAsync(grant.Id))!.Suggestions.Select(s => s.Field)
            .ShouldBe([GrantHistoryField.MinAmount, GrantHistoryField.ExternalApplicantTypes]);
    }

    [Fact]
    public async Task Gozlenen_tutar_ve_kapanmis_program_onerilmez()
    {
        var observed = Program("Gözlenen " + _suffix);
        observed["para_birimi"] = "EUR (gözlenen)";
        observed["süre_ay"] = "ortalama 20";
        var closed = Program("Kapalı " + _suffix);
        closed["durum"] = "kapandı";
        await ImportAsync(observed, closed);

        var first = await CreateGrantAsync("Gözlenen " + _suffix);
        await _history.LinkAsync(first.Id, await FindIdAsync("Gözlenen " + _suffix));
        var fields = (await _history.FindForProgramAsync(first.Id))!.Suggestions.Select(s => s.Field).ToList();
        fields.ShouldNotContain(GrantHistoryField.MinAmount);
        fields.ShouldNotContain(GrantHistoryField.MaxAmount);
        fields.ShouldNotContain(GrantHistoryField.ProjectDuration);

        var second = await CreateGrantAsync("Kapalı " + _suffix);
        await _history.LinkAsync(second.Id, await FindIdAsync("Kapalı " + _suffix));
        (await _history.FindForProgramAsync(second.Id))!.Suggestions.ShouldBeEmpty();
    }

    [Fact]
    public async Task Aday_onerilir_ama_onaysiz_kullanilmaz_ve_karsiligi_yok_karari_kalir()
    {
        var name = "Kırsal Kalkınma Desteği " + _suffix;
        await ImportAsync(Program(name, Youth()), Program("Bambaşka Burs Çağrısı"));
        var grant = await CreateGrantAsync(name);

        var row = (await _history.GetBoardAsync()).Matches.Single(m => m.GrantId == grant.Id);
        row.State.ShouldBe(GrantHistoryLinkState.Bekliyor);
        row.HistoryProgramId.ShouldBe(await FindIdAsync(name));
        (await _history.FindForProgramAsync(grant.Id)).ShouldBeNull();

        await _history.MarkNoMatchAsync(grant.Id);
        row = (await _history.GetBoardAsync()).Matches.Single(m => m.GrantId == grant.Id);
        (row.State, row.HistoryProgramId).ShouldBe((GrantHistoryLinkState.KarsiligiYok, (Guid?)null));

        await _history.UnlinkAsync(grant.Id);
        (await _history.GetBoardAsync()).Matches.Single(m => m.GrantId == grant.Id).State.ShouldBe(GrantHistoryLinkState.Bekliyor);
    }

    [Fact]
    public async Task Firma_ozeti_cagrida_gorur_skoru_degismez_ve_az_veride_gormez()
    {
        var rich = "Zengin Program " + _suffix;
        var poor = "Az Veri " + _suffix;
        await ImportAsync(Program(rich, Youth()), Program(poor, Period("2025", new { dernek = 19 }, new { })));
        var richCall = await CreateCallAsync(await CreateGrantAsync(rich));
        var poorCall = await CreateCallAsync(await CreateGrantAsync(poor));
        var recommendations = GetRequiredService<IGrantRecommendationAppService>();

        var tenant = await GetRequiredService<ITenantManager>().CreateAsync("Firma " + _suffix);
        await GetRequiredService<ITenantRepository>().InsertAsync(tenant, autoSave: true);
        async Task<GrantCallDetailDto> ReadAsync(GrantCall call)
        {
            using (_currentTenant.Change(tenant.Id)) { return await recommendations.GetCallDetailAsync(call.Id); }
        }

        var before = await ReadAsync(richCall);
        before.WinnerHistory.ShouldBeNull("eşlenmemiş program gösterilmez");

        await _history.LinkAsync(richCall.GrantId, await FindIdAsync(rich));
        await _history.LinkAsync(poorCall.GrantId, await FindIdAsync(poor));

        var after = await ReadAsync(richCall);
        after.WinnerHistory!.WinnerCount.ShouldBe(20);
        after.WinnerHistory.Currency.ShouldBe("EUR");
        JsonSerializer.Serialize(after.WinnerHistory).ShouldNotContain("Saklanmayacak");
        after.Score.ShouldBe(before.Score);
        after.Bucket.ShouldBe(before.Bucket);
        (await ReadAsync(poorCall)).WinnerHistory.ShouldBeNull();

        using (_currentTenant.Change(tenant.Id))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => _history.GetBoardAsync());
            await Should.ThrowAsync<AbpAuthorizationException>(() => _history.LinkAsync(richCall.GrantId, Guid.NewGuid()));
        }
    }

    private async Task<GrantCall> CreateCallAsync(Grant grant)
    {
        var call = new GrantCall(Guid.NewGuid(), grant.Id, "2026/1", GrantCallStatus.Acik);
        call.SetSchedule(null, GetRequiredService<IClock>().Now.Date.AddDays(20));
        return await GetRequiredService<IRepository<GrantCall, Guid>>().InsertAsync(call, autoSave: true);
    }
}
