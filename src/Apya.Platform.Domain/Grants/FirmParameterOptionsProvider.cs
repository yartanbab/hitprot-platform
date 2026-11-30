using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// Seçimli parametrenin bir seçeneği. <see cref="Value"/> saklanan kararlı anahtardır. Görünen ad ya
/// doğrudan <see cref="Label"/> (program adı, sektör etiketi) ya da yerelleştirme anahtarı
/// <see cref="LabelKey"/>'dir (tematik alan, destek türü) — sunum katmanı çevirir.
/// </summary>
public sealed record FirmParameterOption(string Value, string? Label = null, string? LabelKey = null);

/// <summary>
/// Seçenekleri katalogdan çözülen tanımların seçeneklerini okur (<see cref="FirmParameterOptionsSource"/>).
///
/// <para>🔴 Hibe kataloğu ve program etiketleri HOST verisidir (TenantId null): kurum bağlamında ABP'nin
/// kiracı süzgeci onları gizler, bu yüzden süzgeç kapatılıp yalnız host satırları okunur — kurumların
/// kendi kayıtları seçenek olmaz.</para>
/// </summary>
public class FirmParameterOptionsProvider : DomainService
{
    /// <summary>"Geri ödemeli" destek türü enum'da değil programın geri ödeme tipinde durur; anahtarı sabittir.</summary>
    public const string RepayableSupportKey = "GeriOdemeli";

    private readonly IRepository<Grant, Guid> _grantRepository;
    private readonly IRepository<GrantCriteriaTag, Guid> _tagRepository;
    private readonly IDataFilter<IMultiTenant> _tenantFilter;

    public FirmParameterOptionsProvider(
        IRepository<Grant, Guid> grantRepository,
        IRepository<GrantCriteriaTag, Guid> tagRepository,
        IDataFilter<IMultiTenant> tenantFilter)
    {
        _grantRepository = grantRepository;
        _tagRepository = tagRepository;
        _tenantFilter = tenantFilter;
    }

    /// <summary>Tanımların seçenekleri; her kaynak bir kez okunur. Sabit kaynaklı tanım için tanımdaki liste.</summary>
    public async Task<Dictionary<Guid, IReadOnlyList<FirmParameterOption>>> GetManyAsync(IEnumerable<FirmParameterDefinition> definitions)
    {
        var bySource = new Dictionary<FirmParameterOptionsSource, IReadOnlyList<FirmParameterOption>>();
        var result = new Dictionary<Guid, IReadOnlyList<FirmParameterOption>>();
        foreach (var definition in definitions.Where(d => d.DataType is FirmParameterDataType.Select or FirmParameterDataType.MultiSelect))
        {
            if (definition.OptionsSource == FirmParameterOptionsSource.Sabit)
            {
                result[definition.Id] = definition.GetOptions().Select(o => new FirmParameterOption(o, o)).ToList();
                continue;
            }
            if (!bySource.TryGetValue(definition.OptionsSource, out var options))
            {
                options = await ReadAsync(definition.OptionsSource);
                bySource[definition.OptionsSource] = options;
            }
            result[definition.Id] = options;
        }
        return result;
    }

    /// <summary>Kaydedilecek değerin doğrulanacağı anahtarlar; sabit kaynakta null (tanımdaki liste geçerli).</summary>
    public async Task<IReadOnlyCollection<string>?> GetValuesAsync(FirmParameterDefinition definition)
        => definition.OptionsSource == FirmParameterOptionsSource.Sabit
           || definition.DataType is not (FirmParameterDataType.Select or FirmParameterDataType.MultiSelect)
            ? null
            : (await ReadAsync(definition.OptionsSource)).Select(o => o.Value).ToHashSet(StringComparer.Ordinal);

    private async Task<IReadOnlyList<FirmParameterOption>> ReadAsync(FirmParameterOptionsSource source)
    {
        switch (source)
        {
            case FirmParameterOptionsSource.HibeProgramlari:
                List<Grant> grants;
                using (_tenantFilter.Disable())
                {
                    grants = await _grantRepository.GetListAsync(g => g.TenantId == null);
                }
                return grants
                    .OrderBy(g => g.Name, StringComparer.CurrentCulture)
                    .Select(g => new FirmParameterOption(g.Id.ToString(), $"{g.Name} · {g.Issuer}"))
                    .ToList();

            case FirmParameterOptionsSource.KonuSozlugu:
                List<string> sectors;
                using (_tenantFilter.Disable())
                {
                    sectors = (await _tagRepository.GetListAsync(t => t.TenantId == null && t.Kind == GrantCriteriaKind.Sektor))
                        .Select(t => t.Value.Trim())
                        .Where(v => v.Length > 0)
                        .Distinct(StringComparer.Ordinal)
                        .OrderBy(v => v, StringComparer.CurrentCulture)
                        .ToList();
                }
                // Tematik alan anahtarı enum ADIDIR (etikete de öyle yazılır, bkz. GrantThematicArea).
                // Aynı anahtar iki kez çıkmasın: tematik alan önce gelir, aynı yazılmış sektör etiketi elenir.
                return Enum.GetValues<GrantThematicArea>()
                    .Select(t => new FirmParameterOption(t.ToString(), LabelKey: "Grants:Thematic:" + t))
                    .Concat(sectors.Select(s => new FirmParameterOption(s, s)))
                    .DistinctBy(o => o.Value, StringComparer.Ordinal)
                    .ToList();

            case FirmParameterOptionsSource.DestekTurleri:
                return new[] { new FirmParameterOption(RepayableSupportKey, LabelKey: "FirmData:SupportOption." + RepayableSupportKey) }
                    .Concat(Enum.GetValues<GrantSupportType>()
                        .Where(t => t != GrantSupportType.Belirtilmemis)
                        .Select(t => new FirmParameterOption(t.ToString(), LabelKey: "Grants:SupportType:" + t)))
                    .ToList();

            default:
                return Array.Empty<FirmParameterOption>();
        }
    }
}
