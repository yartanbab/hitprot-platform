using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Xunit;
using Apya.Platform.Grants;

namespace Apya.Platform.EntityFrameworkCore.Grants;

/// <summary>
/// Kaynak tarayıcısının akışı ve kredi önlemleri: sayfa değişmediyse yapay zekâya gidilmez, bir
/// kez bakılan bağlantı yeniden sorulmaz, listede olan çağrı taslak olmaz, yalnız TASLAK üretilir.
/// Sayfa çekici ve yapay zekâ sahtedir — internete ve modele istek gitmez.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantSourceScrape_Tests : PlatformEntityFrameworkCoreTestBase
{
    private const string ListUrl = "https://kurum.gov.tr/duyurular";
    private const string GrantUrl = "https://kurum.gov.tr/duyuru/arge-2027";
    private const string NewsUrl = "https://kurum.gov.tr/duyuru/personel";

    // Alan ilklendiricileri taban kurucudan ÖNCE çalışır: AfterAddApplication bunları görür.
    private readonly FakeFetcher _fetcher = new();
    private readonly FakeAi _ai = new();

    protected override void AfterAddApplication(IServiceCollection services)
    {
        services.AddSingleton<IGrantPageFetcher>(_fetcher);
    }

    public GrantSourceScrape_Tests()
    {
        _fetcher.Pages[ListUrl] = List((GrantUrl, "2027 Yılı Ar-Ge Destek Çağrısı Açıldı"), (NewsUrl, "Uzman Yardımcısı Alım İlanı Sonuçları"));
        _fetcher.Pages[GrantUrl] = Detail("2027 Yılı Ar-Ge Destek Programı başvuruları 15 Ocak 2027'ye kadar alınacaktır.");
        _ai.Verdicts[GrantUrl] = true;
        _ai.Verdicts[NewsUrl] = false;
        _ai.Extraction = Extraction("Ar-Ge Destek Programı 2027", "Test Kurumu");
    }

    private GrantSourceScrapeManager Manager => GetRequiredService<GrantSourceScrapeManager>();
    private IRepository<GrantSource, Guid> Sources => GetRequiredService<IRepository<GrantSource, Guid>>();
    private IRepository<GrantSourceItem, Guid> Items => GetRequiredService<IRepository<GrantSourceItem, Guid>>();
    private IRepository<GrantCall, Guid> Calls => GetRequiredService<IRepository<GrantCall, Guid>>();
    private IRepository<Grant, Guid> Grants => GetRequiredService<IRepository<Grant, Guid>>();

    private IRepository<GrantCriteriaTag, Guid> Tags => GetRequiredService<IRepository<GrantCriteriaTag, Guid>>();

    private async Task<Guid> CreateSourceAsync(GrantSourceReliability reliability = GrantSourceReliability.Ikincil)
    {
        var id = Guid.NewGuid();
        await WithUnitOfWorkAsync(() => Sources.InsertAsync(new GrantSource(id, "Test Kaynağı " + id.ToString("N")[..6]) { Url = ListUrl, Reliability = reliability }));
        return id;
    }

    private async Task<GrantScrapeOutcome> ScrapeAsync(Guid sourceId)
    {
        GrantScrapeOutcome outcome = null!;
        await WithUnitOfWorkAsync(async () => outcome = await Manager.ScrapeAsync(await Sources.GetAsync(sourceId), _ai));
        return outcome;
    }

    private async Task<T> QueryAsync<T>(Func<Task<T>> query)
    {
        T result = default!;
        await WithUnitOfWorkAsync(async () => result = await query());
        return result;
    }

    [Fact]
    public async Task Hibe_basligi_kaynaga_bagli_taslak_cagriya_donusur()
    {
        var sourceId = await CreateSourceAsync();

        var outcome = await ScrapeAsync(sourceId);

        outcome.Status.ShouldBe(GrantScrapeRunStatus.Basarili, outcome.Message);
        outcome.FoundCount.ShouldBe(2);
        outcome.NewCount.ShouldBe(1);

        var call = await QueryAsync(() => Calls.SingleAsync(c => c.SourceId == sourceId));
        call.Status.ShouldBe(GrantCallStatus.Taslak, "kazıma yalnız taslak üretir");
        call.Origin.ShouldBe(GrantCallOrigin.Kazima);
        call.SourceUrl.ShouldBe(GrantUrl);
        call.Period.ShouldBe("2027/1");
        call.Deadline.ShouldBe(new DateTime(2027, 1, 15));

        var grant = await QueryAsync(() => Grants.GetAsync(call.GrantId));
        grant.Name.ShouldBe("Ar-Ge Destek Programı 2027");
        grant.Currency.ShouldBe(GrantCurrencies.Eur);
        grant.MaxAmount.ShouldBe(500000m);

        var items = await QueryAsync(() => Items.GetListAsync(i => i.SourceId == sourceId));
        items.Single(i => i.Url == GrantUrl).State.ShouldBe(GrantSourceItemState.TaslakOlustu);
        items.Single(i => i.Url == NewsUrl).State.ShouldBe(GrantSourceItemState.HibeDegil);
        _ai.ExtractedUrls.ShouldBe(new List<string> { GrantUrl }, customMessage: "hibe olmayan başlığın detayı okunmaz");
    }

    [Fact]
    public async Task Sayfa_degismediyse_yapay_zekaya_gidilmez_degisince_yalniz_yeni_baslik_sorulur()
    {
        var sourceId = await CreateSourceAsync();
        await ScrapeAsync(sourceId);
        var classifiedSoFar = _ai.ClassifiedUrls.Count;

        var second = await ScrapeAsync(sourceId);

        second.Status.ShouldBe(GrantScrapeRunStatus.Basarili);
        second.NewCount.ShouldBe(0);
        _ai.ClassifiedUrls.Count.ShouldBe(classifiedSoFar, "sayfa aynı: başlık sorulmaz");
        _ai.ExtractedUrls.Count.ShouldBe(1, "taslağa dönüşen detay yeniden okunmaz");

        const string extra = "https://kurum.gov.tr/duyuru/kadin-girisimci";
        _fetcher.Pages[ListUrl] = List(
            (GrantUrl, "2027 Yılı Ar-Ge Destek Çağrısı Açıldı"),
            (NewsUrl, "Uzman Yardımcısı Alım İlanı Sonuçları"),
            (extra, "Kadın Girişimci Hibe Programı Duyurusu"));
        _ai.Verdicts[extra] = false;

        await ScrapeAsync(sourceId);

        _ai.ClassifiedUrls.Skip(classifiedSoFar).ToList().ShouldBe(new List<string> { extra }, customMessage: "yalnız yeni bağlantı modele gider");
    }

    [Fact]
    public async Task Listede_acik_cagrisi_olan_program_mukerrer_sayilir()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var existing = await Grants.InsertAsync(new Grant(Guid.NewGuid(), "AR-GE  Destek Programı 2027", "Test Kurumu", 0m, 0));
            await Calls.InsertAsync(new GrantCall(Guid.NewGuid(), existing.Id, "2026/2", GrantCallStatus.Acik));
        });
        var sourceId = await CreateSourceAsync();

        var outcome = await ScrapeAsync(sourceId);

        outcome.NewCount.ShouldBe(0);
        (await QueryAsync(() => Calls.CountAsync(c => c.SourceId == sourceId))).ShouldBe(0);
        var item = await QueryAsync(() => Items.SingleAsync(i => i.SourceId == sourceId && i.Url == GrantUrl));
        item.State.ShouldBe(GrantSourceItemState.Mukerrer, "ad büyük/küçük harf ve boşluk farkıyla eşleşir");
        item.GrantCallId.ShouldNotBeNull();
    }

    [Fact]
    public async Task Kurum_adi_farkli_yazilmis_duyuru_ayni_programi_ikinci_kez_acmaz()
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var existing = new Grant(Guid.NewGuid(), "Ar-Ge Destek Programı 2027", "TEST  KURUMU", 0m, 0);
            await GetRequiredService<GrantIssuerManager>().LinkAsync(existing);
            await Grants.InsertAsync(existing);
            await Calls.InsertAsync(new GrantCall(Guid.NewGuid(), existing.Id, "2026/2", GrantCallStatus.Acik));
        });
        var sourceId = await CreateSourceAsync();

        (await ScrapeAsync(sourceId)).NewCount.ShouldBe(0);
        (await QueryAsync(() => Grants.CountAsync(g => g.Name == "Ar-Ge Destek Programı 2027"))).ShouldBe(1);
    }

    [Fact]
    public async Task Liste_sayfasi_acilmazsa_kosu_hatali_olur()
    {
        _fetcher.Pages.Remove(ListUrl);
        var sourceId = await CreateSourceAsync();

        var outcome = await ScrapeAsync(sourceId);

        outcome.Status.ShouldBe(GrantScrapeRunStatus.Hatali);
        outcome.Message!.ShouldContain("Liste sayfası okunamadı");
        _ai.ClassifiedUrls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Yapay_zeka_hata_verirse_ozet_kaydedilmez_sonraki_kosu_yeniden_dener()
    {
        var sourceId = await CreateSourceAsync();
        _ai.FailClassify = true;

        var failed = await ScrapeAsync(sourceId);

        failed.Status.ShouldBe(GrantScrapeRunStatus.Hatali);
        (await QueryAsync(() => Sources.GetAsync(sourceId))).ListFingerprint.ShouldBeNull();

        _ai.FailClassify = false;
        var retried = await ScrapeAsync(sourceId);

        retried.Status.ShouldBe(GrantScrapeRunStatus.Basarili);
        retried.NewCount.ShouldBe(1);
    }

    [Fact]
    public async Task Siniflandirmada_kota_dolarsa_kosu_atlanir_ve_ozet_kaydedilmez()
    {
        var sourceId = await CreateSourceAsync();
        _ai.QuotaOnClassify = true;

        var outcome = await ScrapeAsync(sourceId);

        outcome.Status.ShouldBe(GrantScrapeRunStatus.Atlandi);
        outcome.QuotaExhausted.ShouldBeTrue();
        (await QueryAsync(() => Sources.GetAsync(sourceId))).ListFingerprint.ShouldBeNull("yarın yeniden sınıflandırılmalı");
    }

    [Fact]
    public async Task Detayda_kota_dolarsa_baglanti_bekler_ertesi_kosu_yalniz_detayi_okur()
    {
        var sourceId = await CreateSourceAsync();
        _ai.QuotaOnExtract = true;

        var outcome = await ScrapeAsync(sourceId);

        outcome.Status.ShouldBe(GrantScrapeRunStatus.Atlandi);
        outcome.QuotaExhausted.ShouldBeTrue();
        var item = await QueryAsync(() => Items.SingleAsync(i => i.SourceId == sourceId && i.Url == GrantUrl));
        item.State.ShouldBe(GrantSourceItemState.Bekliyor);
        var classified = _ai.ClassifiedUrls.Count;

        _ai.QuotaOnExtract = false;
        var next = await ScrapeAsync(sourceId);

        next.Status.ShouldBe(GrantScrapeRunStatus.Basarili);
        next.NewCount.ShouldBe(1);
        _ai.ClassifiedUrls.Count.ShouldBe(classified, "sınıflandırma ilk koşuda tamamlandı; başlıklar yeniden sorulmaz");
    }

    [Fact]
    public async Task Turkiyeden_basvurulamayan_cagri_taslak_olmaz()
    {
        _ai.Extraction = _ai.Extraction with { EligibleFromTurkey = false, Reason = "Yalnız AB üye devletleri." };
        var sourceId = await CreateSourceAsync();

        var outcome = await ScrapeAsync(sourceId);

        outcome.NewCount.ShouldBe(0);
        var item = await QueryAsync(() => Items.SingleAsync(i => i.SourceId == sourceId && i.Url == GrantUrl));
        item.State.ShouldBe(GrantSourceItemState.HibeDegil);
        item.Note.ShouldBe("Yalnız AB üye devletleri.");
    }

    [Fact]
    public async Task Resmi_kaynagin_eksiksiz_ve_guvenli_cagrisi_otomatik_yayinlanir()
    {
        var sourceId = await CreateSourceAsync(GrantSourceReliability.Resmi);
        _ai.Extraction = PublishableExtraction();

        var outcome = await ScrapeAsync(sourceId);

        outcome.Message!.ShouldContain("1 çağrı otomatik yayınlandı");
        outcome.PublishedCount.ShouldBe(1);
        var call = await QueryAsync(() => Calls.SingleAsync(c => c.SourceId == sourceId));
        call.Status.ShouldBe(GrantCallStatus.Acik, "kapıdan geçen çağrı yayına alınır; duyuruyu saatlik iş yapar");

        var tags = await QueryAsync(() => Tags.GetListAsync(t => t.GrantId == call.GrantId));
        tags.Where(t => t.Kind == GrantCriteriaKind.Sektor).Select(t => t.Value).ShouldBe(new[] { "yazılım", "imalat" }, ignoreOrder: true);
        tags.Where(t => t.Kind == GrantCriteriaKind.Bolge).Select(t => t.Value).ShouldBe(new[] { "Konya" }, "tanınmayan il atlanır");
        tags.Where(t => t.Kind == GrantCriteriaKind.AnahtarKelime).Select(t => t.Value).ShouldBe(new[] { "dijital dönüşüm" });

        var item = await QueryAsync(() => Items.SingleAsync(i => i.Url == GrantUrl && i.SourceId == sourceId));
        item.Note.ShouldBeNull();
    }

    [Theory]
    [InlineData("ikincil", "resmî değil")]
    [InlineData("dusuk-guven", "SupportRatePercent")]
    [InlineData("etiketsiz", "CriteriaTags")]
    [InlineData("gecmis-tarih", "Son başvuru tarihi")]
    [InlineData("turkiye-belirsiz", "Türkiye")]
    public async Task Kapidan_gecemeyen_cagri_taslakta_kalir_nedeni_not_edilir(string scenario, string reason)
    {
        var sourceId = await CreateSourceAsync(scenario == "ikincil" ? GrantSourceReliability.Ikincil : GrantSourceReliability.Resmi);
        var extraction = PublishableExtraction();
        _ai.Extraction = scenario switch
        {
            "dusuk-guven" => extraction with { Fields = Replace(extraction, GrantTextExtractor.FieldSupportRate, "60", 60) },
            "etiketsiz" => extraction with { Fields = extraction.Fields.Where(f => !GrantTextExtractor.TagFields.Contains(f.FieldKey)).ToList() },
            "gecmis-tarih" => extraction with { Fields = Replace(extraction, GrantTextExtractor.FieldDeadline, "2020-01-15", 95) },
            "turkiye-belirsiz" => extraction with { EligibleFromTurkey = null },
            _ => extraction
        };

        await ScrapeAsync(sourceId);

        var call = await QueryAsync(() => Calls.SingleAsync(c => c.SourceId == sourceId));
        call.Status.ShouldBe(GrantCallStatus.Taslak);
        var item = await QueryAsync(() => Items.SingleAsync(i => i.Url == GrantUrl && i.SourceId == sourceId));
        item.State.ShouldBe(GrantSourceItemState.TaslakOlustu);
        item.Note.ShouldNotBeNull().ShouldContain(reason);
    }

    [Theory]
    [InlineData("https://www.kosgeb.gov.tr/duyurular", "https://kosgeb.gov.tr/site/tr/genel/detay/1", true)]
    [InlineData("https://kosgeb.gov.tr/duyurular", "https://destek.kosgeb.gov.tr/cagri/5", true)]
    [InlineData("https://kosgeb.gov.tr/duyurular", "https://kosgeb.gov.tr.example.com/cagri", false)]
    [InlineData("https://kosgeb.gov.tr/duyurular", "https://hibeler.net/kosgeb-cagri", false)]
    [InlineData("https://kosgeb.gov.tr/duyurular", "ftp://kosgeb.gov.tr/cagri", false)]
    [InlineData(null, "https://kosgeb.gov.tr/cagri", false)]
    public void Duyuru_kaynagin_kendi_sitesinde_olmali(string? sourceUrl, string callUrl, bool expected)
        => GrantAutoPublishGate.IsOnSourceSite(sourceUrl, callUrl).ShouldBe(expected);

    private static GrantCallExtraction PublishableExtraction()
    {
        var baseline = Extraction("Dijital Dönüşüm Destek Programı", "Test Kurumu");
        return baseline with
        {
            Fields = Replace(baseline, GrantTextExtractor.FieldDeadline, "2030-06-30", 95)
                .Concat(new[]
                {
                    new GrantDraftFieldInput(GrantTextExtractor.FieldSupportRate, "60", 90, "%60 oranında"),
                    new GrantDraftFieldInput(GrantTextExtractor.FieldDuration, "24", 85, "en çok 24 ay"),
                    new GrantDraftFieldInput(GrantTextExtractor.FieldSectors, "yazılım, imalat", 85, "yazılım ve imalat"),
                    new GrantDraftFieldInput(GrantTextExtractor.FieldRegions, "Konya, Atlantis", 90, "Konya"),
                    new GrantDraftFieldInput(GrantTextExtractor.FieldKeywords, "dijital dönüşüm", 80, "dijital dönüşüm")
                })
                .ToList()
        };
    }

    private static List<GrantDraftFieldInput> Replace(GrantCallExtraction extraction, string key, string value, int confidence)
        => extraction.Fields.Where(f => f.FieldKey != key)
            .Append(new GrantDraftFieldInput(key, value, confidence, value))
            .ToList();

    private static string List(params (string Url, string Title)[] links)
        => "<html><body><ul>" + string.Concat(links.Select(l => $"<li><a href=\"{l.Url}\">{l.Title}</a></li>")) + "</ul></body></html>";

    private static string Detail(string sentence)
        => "<html><body><h1>Duyuru</h1>" + string.Concat(Enumerable.Repeat($"<p>{sentence}</p>", 5)) + "</body></html>";

    private static GrantCallExtraction Extraction(string name, string issuer) => new(
        true, true, null, GrantCurrencies.Eur, "Açık çağrı.",
        [
            new GrantDraftFieldInput(GrantTextExtractor.FieldName, name, 95, name),
            new GrantDraftFieldInput(GrantTextExtractor.FieldIssuer, issuer, 90, issuer),
            new GrantDraftFieldInput(GrantTextExtractor.FieldDeadline, "2027-01-15", 90, "15 Ocak 2027"),
            new GrantDraftFieldInput(GrantTextExtractor.FieldMaxAmount, "500000", 70, "500.000 Avro")
        ]);

    private sealed class FakeFetcher : IGrantPageFetcher
    {
        public Dictionary<string, string> Pages { get; } = new();

        public Task<GrantFetchedPage> FetchAsync(string url, CancellationToken cancellationToken = default)
            => Pages.TryGetValue(url, out var html)
                ? Task.FromResult(new GrantFetchedPage(url, html))
                : throw new GrantPageFetchException("Sunucu 503 döndü.");
    }

    private sealed class FakeAi : IGrantScrapeAi
    {
        public Dictionary<string, bool> Verdicts { get; } = new();
        public GrantCallExtraction Extraction { get; set; } = null!;
        public bool FailClassify { get; set; }
        public bool QuotaOnClassify { get; set; }
        public bool QuotaOnExtract { get; set; }
        public List<string> ClassifiedUrls { get; } = new();
        public List<string> ExtractedUrls { get; } = new();

        public Task<IReadOnlyList<GrantLinkVerdict>> ClassifyAsync(GrantSource source, IReadOnlyList<GrantPageLink> links, CancellationToken cancellationToken = default)
        {
            if (FailClassify)
            {
                throw new InvalidOperationException("Sağlayıcı kullanılamıyor.");
            }
            if (QuotaOnClassify)
            {
                throw new BusinessException(PlatformDomainErrorCodes.AiQuotaExceeded);
            }
            ClassifiedUrls.AddRange(links.Select(l => l.Url));
            IReadOnlyList<GrantLinkVerdict> verdicts = links
                .Where(l => Verdicts.ContainsKey(l.Url))
                .Select(l => new GrantLinkVerdict(l.Url, Verdicts[l.Url], null))
                .ToList();
            return Task.FromResult(verdicts);
        }

        public Task<GrantCallExtraction> ExtractAsync(GrantSource source, GrantPageLink link, string pageText, CancellationToken cancellationToken = default)
        {
            if (QuotaOnExtract)
            {
                throw new BusinessException(PlatformDomainErrorCodes.AiQuotaExceeded);
            }
            ExtractedUrls.Add(link.Url);
            return Task.FromResult(Extraction);
        }
    }
}
