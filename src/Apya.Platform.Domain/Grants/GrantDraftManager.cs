using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Apya.Platform.Grants;

/// <summary>Taslağın tek alanı: anahtar, ham değer, güven, alıntı ve host'un onay durumu.</summary>
public sealed record GrantDraftFieldInput(
    string FieldKey,
    string? Value,
    int Confidence,
    string? Excerpt,
    GrantDraftFieldStatus Status = GrantDraftFieldStatus.Beklemede);

/// <summary>Taslak oluşturma isteği. <see cref="ExistingGrant"/> doluysa yalnız yeni dönem (çağrı) açılır.</summary>
public sealed record GrantDraftRequest(IReadOnlyList<GrantDraftFieldInput> Fields)
{
    /// <summary>Programın kaynak adresi (yeni program oluşturulurken yazılır).</summary>
    public string? GrantSourceUrl { get; init; }

    /// <summary>Çağrının kaynak adresi (kazımada duyuru sayfası).</summary>
    public string? CallSourceUrl { get; init; }

    public string? Period { get; init; }

    /// <summary>Tutarların para birimi (yeni programda). Boşsa programın varsayılanı (TRY) kalır.</summary>
    public string? Currency { get; init; }

    public GrantCallOrigin Origin { get; init; } = GrantCallOrigin.Elle;
    public Guid? SourceId { get; init; }

    /// <summary>
    /// Aynı programın yeni dönemi: program değiştirilmez (parametreleri, NACE'si, belge şartı
    /// host'un onayladığı hâliyle kalır), yalnız taslak çağrı ve alan kayıtları eklenir.
    /// </summary>
    public Grant? ExistingGrant { get; init; }
}

public sealed record GrantDraftResult(Grant Grant, GrantCall Call, int SavedFieldCount);

/// <summary>
/// 3a/1a · Taslak çağrı üretiminin TEK yolu: elle hibe girme ekranı da kaynak tarayıcısı da
/// buradan geçer. Üretilen çağrı daima <see cref="GrantCallStatus.Taslak"/>'tır — yayın kararı
/// 1b'deki parametre formunda verilir.
/// </summary>
public class GrantDraftManager : DomainService
{
    /// <summary><see cref="GrantDraftField.RawValue"/> ve alıntı kolonlarının sınırı.</summary>
    public const int MaxFieldTextLength = 512;

    /// <summary><see cref="GrantCriteriaTag.Value"/> kolonunun sınırı.</summary>
    private const int MaxTagLength = 64;

    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<GrantDraftField, Guid> _fieldRepo;
    private readonly IRepository<GrantCriteriaTag, Guid> _criteriaRepo;
    private readonly IRepository<GrantDocumentRequirement, Guid> _documentRepo;
    private readonly GrantIssuerManager _issuers;

    public GrantDraftManager(
        IRepository<Grant, Guid> grantRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<GrantDraftField, Guid> fieldRepo,
        IRepository<GrantCriteriaTag, Guid> criteriaRepo,
        IRepository<GrantDocumentRequirement, Guid> documentRepo,
        GrantIssuerManager issuers)
    {
        _grantRepo = grantRepo;
        _callRepo = callRepo;
        _fieldRepo = fieldRepo;
        _criteriaRepo = criteriaRepo;
        _documentRepo = documentRepo;
        _issuers = issuers;
    }

    public async Task<GrantDraftResult> CreateAsync(GrantDraftRequest request)
    {
        var values = request.Fields
            .Where(f => !string.IsNullOrWhiteSpace(f.Value))
            .GroupBy(f => f.FieldKey)
            .ToDictionary(g => g.Key, g => g.First());

        var grant = request.ExistingGrant ?? await CreateGrantAsync(values, request);

        var deadline = Date(values, GrantTextExtractor.FieldDeadline);
        var period = string.IsNullOrWhiteSpace(request.Period)
            // Dönem çıkarılmıyor; son başvuru yılından türetilir, o da yoksa bu yıl.
            ? $"{(deadline?.Year ?? Clock.Now.Year)}/1"
            : request.Period!.Trim();

        var call = new GrantCall(GuidGenerator.Create(), grant.Id, period, GrantCallStatus.Taslak)
        {
            Origin = request.Origin,
            SourceId = request.SourceId,
            SourceUrl = request.CallSourceUrl
        };
        call.SetSchedule(null, deadline);
        await _callRepo.InsertAsync(call, autoSave: true);

        var savedFieldCount = await SaveDraftFieldsAsync(call.Id, request.Fields);
        return new GrantDraftResult(grant, call, savedFieldCount);
    }

    private async Task<Grant> CreateGrantAsync(IReadOnlyDictionary<string, GrantDraftFieldInput> values, GrantDraftRequest request)
    {
        var name = Text(values, GrantTextExtractor.FieldName);
        var issuer = Text(values, GrantTextExtractor.FieldIssuer);
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(issuer))
        {
            // Ad ve kurum kolonları NOT NULL; eksikken uydurma değer yazmaktansa reddedilir.
            throw new BusinessException(PlatformDomainErrorCodes.GrantDraftIdentityRequired);
        }

        var grant = new Grant(GuidGenerator.Create(), name!, issuer!, 0m, 0)
        {
            Description = string.Empty,
            SourceUrl = request.GrantSourceUrl
        };
        if (GrantCurrencies.IsSupported(request.Currency))
        {
            grant.Currency = request.Currency!;
        }
        // Ayrıştırma TEK yerde: parametre formunun "nereden geldi" karşılaştırması da aynı
        // kuralı kullanır, yoksa biçim farkı sahte "metinden farklı" uyarısı üretirdi.
        foreach (var (key, field) in values)
        {
            GrantDraftValueParser.TryApply(grant, key, field.Value);
        }
        // Taramada ilk kez görülen kurum merkezin onayını bekler.
        await _issuers.LinkAsync(grant, request.Origin == GrantCallOrigin.Kazima ? GrantIssuerOrigin.Tarama : GrantIssuerOrigin.Elle);
        await _grantRepo.InsertAsync(grant, autoSave: true);

        await SaveChildrenAsync(grant.Id, values);
        return grant;
    }

    /// <summary>NACE ve belge şartı programın child kayıtlarına gider.</summary>
    private async Task SaveChildrenAsync(Guid grantId, IReadOnlyDictionary<string, GrantDraftFieldInput> values)
    {
        var nace = Text(values, GrantTextExtractor.FieldNace);
        if (nace != null)
        {
            await _criteriaRepo.InsertAsync(
                new GrantCriteriaTag(GuidGenerator.Create(), grantId, GrantCriteriaKind.NaceKodu, nace),
                autoSave: true);
        }

        // Hedefleme etiketleri: tanınmayan il atlanır (il birebir eşleşir), etiket kolonu 64 karakter.
        var tags = Items(values, GrantTextExtractor.FieldSectors).Select(v => (GrantCriteriaKind.Sektor, v))
            .Concat(Items(values, GrantTextExtractor.FieldKeywords).Select(v => (GrantCriteriaKind.AnahtarKelime, v)))
            .Concat(Items(values, GrantTextExtractor.FieldRegions)
                .Select(v => TurkeyProvinces.Find(v)?.Name).OfType<string>().Select(v => (GrantCriteriaKind.Bolge, v)))
            .Where(t => t.v.Length <= MaxTagLength)
            .Distinct();
        foreach (var (kind, value) in tags)
        {
            await _criteriaRepo.InsertAsync(new GrantCriteriaTag(GuidGenerator.Create(), grantId, kind, value), autoSave: true);
        }

        var document = Text(values, GrantTextExtractor.FieldDocument);
        if (document != null)
        {
            await _documentRepo.InsertAsync(
                new GrantDocumentRequirement(GuidGenerator.Create(), grantId, 0, document)
                {
                    Obligation = GrantDocumentObligation.Zorunlu,
                    UploaderParty = GrantPartyRole.Firma,
                    RequiresWetSignature = GrantDocumentSignatureRules.InfersWetSignature(document),
                    RequiresStamp = GrantDocumentSignatureRules.InfersStamp(document)
                },
                autoSave: true);
        }
    }

    /// <summary>
    /// Alanların ham hâli saklanır: 1a kuyruğundaki "alan güveni" ve 1b'deki sarı işaret
    /// bu kayıtlardan gelir. Boş alanlar da yazılır — "çıkarılamadı" bilgisi de bilgidir.
    /// </summary>
    private async Task<int> SaveDraftFieldsAsync(Guid callId, IReadOnlyList<GrantDraftFieldInput> fields)
    {
        var saved = 0;
        foreach (var f in fields.GroupBy(x => x.FieldKey).Select(g => g.First()))
        {
            await _fieldRepo.InsertAsync(
                new GrantDraftField(GuidGenerator.Create(), callId, f.FieldKey)
                {
                    RawValue = Truncate(f.Value),
                    Confidence = string.IsNullOrWhiteSpace(f.Value) ? 0 : f.Confidence,
                    Status = f.Status,
                    SourceExcerpt = Truncate(f.Excerpt)
                },
                autoSave: true);
            saved++;
        }
        return saved;
    }

    private static string? Truncate(string? s)
        => s is { Length: > MaxFieldTextLength } ? s[..MaxFieldTextLength] : s;

    private static string? Text(IReadOnlyDictionary<string, GrantDraftFieldInput> v, string key)
        => v.TryGetValue(key, out var f) && !string.IsNullOrWhiteSpace(f.Value) ? f.Value!.Trim() : null;

    private static IEnumerable<string> Items(IReadOnlyDictionary<string, GrantDraftFieldInput> v, string key)
        => (Text(v, key) ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase);

    private static DateTime? Date(IReadOnlyDictionary<string, GrantDraftFieldInput> v, string key)
        => Text(v, key) is { } s
           && DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d
            : null;
}
