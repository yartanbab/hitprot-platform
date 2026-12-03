using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;

namespace Apya.Platform.Grants;

/// <summary>
/// Hibe kaynağı kataloğunu HOST'a kurar. Liste gömülü <c>Grants/SourceSeedData/grant-sources.json</c>
/// dosyasındadır (günlük hibe taramasının kaynak envanterinden; son erişimi hatalı olanlar pasif gelir).
///
/// <para>🔴 Yeniden çalıştırılabilir; eşleşme adresle (şema, <c>www.</c> ve sondaki eğik çizgi olmadan).
/// Silinmiş kaynak da var sayılır: host'un sildiği kaynak geri gelmez. Var olan kaynağın adına, adresine
/// ve etkinliğine DOKUNULMAZ; yalnız hiç sınıflanmamışsa (<see cref="GrantSourceKind.Diger"/>) tür,
/// güvenilirlik ve sıklık tohumdan dolar.</para>
/// </summary>
public class GrantSourceCatalogDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private const string ResourceName = "Apya.Platform.Grants.SourceSeedData.grant-sources.json";

    private readonly IRepository<GrantSource, Guid> _sourceRepository;
    private readonly IDataFilter<ISoftDelete> _softDeleteFilter;
    private readonly IGuidGenerator _guidGenerator;

    public GrantSourceCatalogDataSeedContributor(
        IRepository<GrantSource, Guid> sourceRepository,
        IDataFilter<ISoftDelete> softDeleteFilter,
        IGuidGenerator guidGenerator)
    {
        _sourceRepository = sourceRepository;
        _softDeleteFilter = softDeleteFilter;
        _guidGenerator = guidGenerator;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        if (context.TenantId != null)
        {
            return; // kaynaklar host kataloğudur
        }

        var seeds = await ReadSeedsAsync();

        using (_softDeleteFilter.Disable())
        {
            var existing = (await _sourceRepository.GetListAsync(s => s.Url != null))
                .GroupBy(s => Normalize(s.Url!))
                .ToDictionary(g => g.Key, g => g.First());

            var created = seeds
                .Where(seed => !existing.ContainsKey(Normalize(seed.Url)))
                .Select(seed => new GrantSource(_guidGenerator.Create(), seed.Name)
                {
                    Url = seed.Url,
                    IsActive = seed.IsActive,
                    Kind = seed.Kind,
                    Reliability = seed.Reliability,
                    Frequency = seed.Frequency
                })
                .ToList();
            if (created.Count > 0)
            {
                await _sourceRepository.InsertManyAsync(created, autoSave: true);
            }

            foreach (var seed in seeds)
            {
                if (existing.TryGetValue(Normalize(seed.Url), out var source)
                    && !source.IsDeleted
                    && source.Kind == GrantSourceKind.Diger)
                {
                    source.Kind = seed.Kind;
                    source.Reliability = seed.Reliability;
                    source.Frequency = seed.Frequency;
                    await _sourceRepository.UpdateAsync(source, autoSave: true);
                }
            }
        }
    }

    public static async Task<GrantSourceSeed[]> ReadSeedsAsync()
    {
        await using var stream = typeof(GrantSourceCatalogDataSeedContributor).Assembly.GetManifestResourceStream(ResourceName)
                                 ?? throw new InvalidOperationException($"Gömülü kaynak bulunamadı: {ResourceName}");
        return (await JsonSerializer.DeserializeAsync<GrantSourceSeed[]>(stream, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        }))!;
    }

    public static string Normalize(string url)
    {
        var t = url.Trim().ToLowerInvariant();
        t = t.Replace("https://", string.Empty).Replace("http://", string.Empty);
        if (t.StartsWith("www."))
        {
            t = t[4..];
        }
        return t.TrimEnd('/');
    }

    public sealed record GrantSourceSeed(
        string Name,
        string Url,
        GrantSourceKind Kind,
        GrantSourceReliability Reliability,
        GrantSourceFrequency Frequency,
        bool IsActive);
}
