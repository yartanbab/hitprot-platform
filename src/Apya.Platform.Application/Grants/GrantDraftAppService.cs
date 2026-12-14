using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;

namespace Apya.Platform.Grants;

/// <summary>
/// 3a · Elle Hibe Girme. Metni <see cref="GrantTextExtractor"/> ile alanlara böler,
/// host'un KABUL ettiklerinden taslak çağrı üretir.
///
/// <para>🔴 Üretilen çağrı daima <see cref="GrantCallStatus.Taslak"/>'tır — yayın kararı
/// 1b'deki parametre formunda verilir. Oluşturma <see cref="GrantDraftManager"/>'dadır;
/// kaynak tarayıcısı da aynı yolu kullanır.</para>
/// </summary>
[Authorize(PlatformPermissions.Grants.Edit)]
[Authorize(PlatformPermissions.Grants.ManageCatalog)]
public class GrantDraftAppService : ApplicationService, IGrantDraftAppService
{
    private readonly GrantDraftManager _draftManager;
    private readonly GrantTextExtractor _extractor;

    public GrantDraftAppService(GrantDraftManager draftManager, GrantTextExtractor extractor)
    {
        _draftManager = draftManager;
        _extractor = extractor;
    }

    public Task<GrantExtractionResultDto> ExtractAsync(ExtractGrantTextInput input)
    {
        EnsureHostContext();

        var found = _extractor.Extract(input.Text)
            .ToDictionary(f => f.FieldKey, f => f);

        // Bulunamayan alanlar da DÖNER (değeri null) — form "boş" satırını gösterip
        // host'un elle doldurmasına izin verir; tasarımdaki "4 boş" durumu budur.
        var fields = GrantTextExtractor.AllFields
            .Select(key => found.TryGetValue(key, out var f)
                ? new GrantExtractedFieldDto
                {
                    FieldKey = key,
                    Value = f.Value,
                    Confidence = f.Confidence,
                    Excerpt = f.Excerpt,
                    Status = GrantDraftFieldStatus.Beklemede
                }
                : new GrantExtractedFieldDto { FieldKey = key, Status = GrantDraftFieldStatus.Beklemede })
            .ToList();

        return Task.FromResult(new GrantExtractionResultDto
        {
            Fields = fields,
            FilledCount = fields.Count(f => !string.IsNullOrWhiteSpace(f.Value)),
            TotalCount = GrantTextExtractor.AllFields.Length
        });
    }

    // Yeni program + çağrı oluşturur: olağan oluşturma yoluyla aynı izin (GrantAppService.Create).
    [Authorize(PlatformPermissions.Grants.Create)]
    public async Task<GrantDraftCreatedDto> CreateDraftAsync(CreateGrantDraftInput input)
    {
        EnsureHostContext();

        var result = await _draftManager.CreateAsync(new GrantDraftRequest(
            input.Fields
                .Select(f => new GrantDraftFieldInput(f.FieldKey, f.Value, f.Confidence, f.Excerpt, f.Status))
                .ToList())
        {
            GrantSourceUrl = input.SourceUrl,
            Period = input.Period,
            Origin = GrantCallOrigin.Elle
        });

        return new GrantDraftCreatedDto
        {
            GrantId = result.Grant.Id,
            GrantCallId = result.Call.Id,
            SavedFieldCount = result.SavedFieldCount
        };
    }

    private void EnsureHostContext()
    {
        if (CurrentTenant.Id != null)
        {
            throw new AbpAuthorizationException("Hibe taslağı yalnızca host bağlamında oluşturulabilir.");
        }
    }
}
