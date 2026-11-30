using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// Kurumun parametre değerlerini yazmanın TEK yolu. Elle giriş de, belgeden çıkarım da
/// buradan geçer; doğrulama ve köken kaydı tek yerde kalır.
/// </summary>
public class FirmParameterManager : DomainService
{
    private readonly IRepository<FirmParameterDefinition, Guid> _definitionRepository;
    private readonly IRepository<FirmParameterValue, Guid> _valueRepository;
    private readonly IDataFilter<IMultiTenant> _tenantFilter;
    private readonly FirmParameterOptionsProvider _optionsProvider;

    public FirmParameterManager(
        IRepository<FirmParameterDefinition, Guid> definitionRepository,
        IRepository<FirmParameterValue, Guid> valueRepository,
        IDataFilter<IMultiTenant> tenantFilter,
        FirmParameterOptionsProvider optionsProvider)
    {
        _definitionRepository = definitionRepository;
        _valueRepository = valueRepository;
        _tenantFilter = tenantFilter;
        _optionsProvider = optionsProvider;
    }

    /// <summary>Yeni tanımı kataloğa ekler. Kod canlı tanımlar arasında benzersizdir.</summary>
    public async Task<FirmParameterDefinition> CreateDefinitionAsync(FirmParameterDefinition definition)
    {
        if (await _definitionRepository.AnyAsync(d => d.Code == definition.Code))
        {
            throw new BusinessException(PlatformDomainErrorCodes.FirmParameterCodeExists);
        }
        return await _definitionRepository.InsertAsync(definition, autoSave: true);
    }

    /// <summary>
    /// Tanımı siler. Sistem parametresi silinemez (motor onu okur); değeri girilmiş tanım da
    /// silinmez — kurumların verisi sahipsiz kalırdı, bunun yerine kullanımdan kaldırılır.
    /// </summary>
    public async Task DeleteDefinitionAsync(Guid definitionId)
    {
        var definition = await _definitionRepository.GetAsync(definitionId);
        if (definition.IsSystem)
        {
            throw new BusinessException(PlatformDomainErrorCodes.FirmParameterSystemLocked).WithData("Name", definition.Name);
        }
        if (await CountValueOwnersAsync(definitionId) > 0)
        {
            throw new BusinessException(PlatformDomainErrorCodes.FirmParameterHasValues).WithData("Name", definition.Name);
        }
        await _definitionRepository.DeleteAsync(definition, autoSave: true);
    }

    /// <summary>
    /// Bu parametreye değer girmiş kurum sayısı. 🔴 Kiracı süzgeci BİLEREK kapatılır: sayım
    /// bütün kurumlar üzerindendir ve yalnız host yönetiminden çağrılır; değerin kendisi okunmaz.
    /// </summary>
    public async Task<int> CountValueOwnersAsync(Guid definitionId)
    {
        using (_tenantFilter.Disable())
        {
            return await _valueRepository.CountAsync(v => v.DefinitionId == definitionId);
        }
    }

    /// <summary>Geçerli kurumun değerini yazar: satır yoksa ekler, varsa üzerine yazar.</summary>
    public async Task<FirmParameterValue> SetValueAsync(
        Guid definitionId,
        FirmParameterInput input,
        FirmParameterOrigin origin)
    {
        var tenantId = RequireTenantId();
        var definition = await _definitionRepository.GetAsync(definitionId);
        var now = Clock.Now;
        if (input.Records != null)
        {
            input = input with
            {
                Records = input.Records
                    .Select(r => r.Id == Guid.Empty ? r with { Id = GuidGenerator.Create() } : r)
                    .ToList()
            };
        }

        // Kiracı süzgeci açık: yalnız geçerli kurumun satırı bulunur. Ayrıntıyla okunur: liste
        // satırları yüklenmeseydi eskiler silinmez, yenilerin yanına eklenirdi.
        var value = await _valueRepository.FindAsync(v => v.DefinitionId == definitionId, includeDetails: true);
        // Seçenekleri katalogdan gelen tanımda (programlar, konu sözlüğü) geçerli değerler okunarak doğrulanır.
        var options = await _optionsProvider.GetValuesAsync(definition);
        if (value == null)
        {
            value = new FirmParameterValue(GuidGenerator.Create(), tenantId, definition, input, origin, now, options);
            value = await _valueRepository.InsertAsync(value, autoSave: true);
        }
        else
        {
            value.Set(definition, input, origin, now, options);
            value = await _valueRepository.UpdateAsync(value, autoSave: true);
        }

        await SyncDerivedAsync(definition, value);
        return value;
    }

    /// <summary>
    /// Kayıt listesine tek satır ekler (belgeden onaylanan satır, kararlar 2026-11-30): mevcut satırlar yerinde
    /// ve kökenleriyle kalır, yeni satır kendi kökenini taşır. İlk sütunu ve yılı aynı satır listede varsa
    /// eklenmez (<see cref="FirmParameterRecords.DuplicateKey"/>).
    /// </summary>
    /// <returns>Eklendiyse true; aynısı zaten varsa false.</returns>
    public async Task<bool> AppendRecordAsync(
        Guid definitionId,
        IReadOnlyDictionary<string, string?> cells,
        FirmParameterOrigin origin)
    {
        RequireTenantId();
        var definition = await _definitionRepository.GetAsync(definitionId);
        var value = await _valueRepository.FindAsync(v => v.DefinitionId == definitionId, includeDetails: true);
        var existing = value?.GetRecords()
                           .Select(r => (IReadOnlyDictionary<string, string?>)FirmParameterRecords.ReadCells(definition, r.CellsJson))
                           .ToList()
                       ?? new List<IReadOnlyDictionary<string, string?>>();

        var key = FirmParameterRecords.DuplicateKey(definition, cells);
        if (existing.Any(row => FirmParameterRecords.DuplicateKey(definition, row) == key))
        {
            return false;
        }

        // Mevcut satırlar kökensiz gönderilir: içerikleri değişmediği için yerinde kalır, kökenleri korunur.
        var records = existing.Select(row => new FirmParameterRecordInput(row))
            .Append(new FirmParameterRecordInput(cells, origin))
            .ToList();
        await SetValueAsync(definitionId, new FirmParameterInput(Records: records), origin);
        return true;
    }

    /// <summary>
    /// Değer değişmeden "hâlâ güncel" teyidi: yalnız güncellik tarihi yenilenir, kaynak ve
    /// doğrulama durumu korunur. Değeri olmayan bilgi teyit edilemez (önce girilmeli).
    /// </summary>
    public async Task<FirmParameterValue> ConfirmValueAsync(Guid definitionId)
    {
        RequireTenantId();
        var definition = await _definitionRepository.GetAsync(definitionId);
        var value = await _valueRepository.FindAsync(v => v.DefinitionId == definitionId, includeDetails: true)
                    ?? throw new BusinessException(PlatformDomainErrorCodes.FirmParameterValueRequired).WithData("Name", definition.Name);
        value.Confirm(Clock.Now);
        value = await _valueRepository.UpdateAsync(value, autoSave: true);
        // Hesaplanan sinyaller listenin güncelliğini taşır: liste teyit edilince onlar da tazelenir.
        await SyncDerivedAsync(definition, value);
        return value;
    }

    /// <summary>
    /// Değeri "bilinmiyor"a döndürür: satır silinir. Sıfır yazmak bunun yerine GEÇMEZ —
    /// sıfır bir değerdir.
    /// </summary>
    public async Task ClearValueAsync(Guid definitionId)
    {
        RequireTenantId();
        await _valueRepository.DeleteAsync(v => v.DefinitionId == definitionId, autoSave: true);
        var definition = await _definitionRepository.FindAsync(definitionId);
        if (definition != null)
        {
            await SyncDerivedAsync(definition, null);
        }
    }

    /// <summary>
    /// Kayıt listesinden hesaplanan sinyalleri (<see cref="FirmParameterCatalog.Derivations"/>) yeniden
    /// yazar. Liste doluysa sayım 0 da bir değerdir; liste "bilinmiyor"sa ya da hesaplanacak sayı
    /// yoksa (bütçesiz satırlar) sinyal de bilinmiyor olur, satırı silinir. Güncellik kaynak listeden
    /// gelir: liste bayatlayınca hesaplanan değer de bayatlar.
    /// </summary>
    private async Task SyncDerivedAsync(FirmParameterDefinition source, FirmParameterValue? value)
    {
        var derivations = FirmParameterCatalog.Derivations.Where(d => d.SourceId == source.Id).ToList();
        if (derivations.Count == 0)
        {
            return;
        }

        var tenantId = RequireTenantId();
        var rows = value == null
            ? new List<IReadOnlyDictionary<string, string?>>()
            : value.GetRecords()
                .Select(r => (IReadOnlyDictionary<string, string?>)FirmParameterRecords.ReadCells(source, r.CellsJson))
                .ToList();
        var origin = new FirmParameterOrigin(FirmParameterSource.Hesaplama);

        foreach (var derivation in derivations)
        {
            // Tanım henüz tohumlanmamış ya da host kapatmışsa yazılacak yer yok.
            var derived = await _definitionRepository.FindAsync(derivation.DefinitionId);
            if (derived == null || !derived.IsActive)
            {
                continue;
            }

            var result = value == null ? null : derivation.Compute(rows);
            var existing = await _valueRepository.FindAsync(v => v.DefinitionId == derivation.DefinitionId, includeDetails: false);
            if (result == null)
            {
                if (existing != null)
                {
                    await _valueRepository.DeleteAsync(existing, autoSave: true);
                }
                continue;
            }

            var input = new FirmParameterInput(Number: result);
            if (existing == null)
            {
                await _valueRepository.InsertAsync(
                    new FirmParameterValue(GuidGenerator.Create(), tenantId, derived, input, origin, value!.ConfirmedAt), autoSave: true);
            }
            else
            {
                existing.Set(derived, input, origin, value!.ConfirmedAt);
                await _valueRepository.UpdateAsync(existing, autoSave: true);
            }
        }
    }

    private Guid RequireTenantId()
        => CurrentTenant.Id ?? throw new BusinessException(PlatformDomainErrorCodes.FirmParameterTenantRequired);
}
