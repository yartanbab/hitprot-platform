using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Tasks;
using AutoMapper;
using AutoMapper.Internal;
using Shouldly;
using Volo.Abp.Mapperly;
using Volo.Abp.ObjectMapping;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.ObjectMapping;

/// <summary>
/// SÖZLEŞME: hiçbir eşleme (AutoMapper ya da Mapperly) sınırsız derinlikte özyineleme yapamaz.
///
/// <para>CVE-2026-32933 (GHSA-rvv3-g6hj-g44x): AutoMapper iç içe geçmiş nesne grafiğini derinlik
/// sınırı olmadan eşler; yeterince derin bir grafik yığını taşırır ve süreç yakalanamaz biçimde
/// çöker. AutoMapper 14.x'e yama yok, ABP 10.0.2 de 15+'ı kaldırmaz. Bizdeki gerçek yüzey görev
/// ağacı: <c>TaskItem.SubTasks → TaskDto.SubTasks</c> kullanıcı verisiyle derinleşebilir ve görev
/// oluşturmada derinlik sınırı yoktur. <c>PlatformApplicationModule</c> bu yüzden bütün eşlemelere
/// MaxDepth koyar (ABP >= 10.2'nin <c>DefaultMaxDepth</c>'i ile aynı davranış). Derleme bu
/// ayarın işlediğini göstermez; yalnız bu testler gösterir. Bkz. Directory.Build.props.</para>
///
/// <para>Görev ağacı artık Mapperly'den eşlenir; Mapperly'de hazır sınır olmadığı için derinliği
/// <c>TaskItemToTaskDtoMapper</c> kendisi sayar. Alt görev testleri o yolu sınar. Kesilen düzeyin ve
/// listelerin ayrıntılı davranışı: TaskMapping_Tests.</para>
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class AutoMapperMaxDepth_Tests : PlatformEntityFrameworkCoreTestBase
{
    private const int MaxDepth = 64;

    [Fact]
    public void Hicbir_esleme_sinirsiz_derinlikte_degildir()
    {
        var typeMaps = GetRequiredService<IConfigurationProvider>().Internal().GetAllTypeMaps();

        typeMaps.ShouldNotBeEmpty();
        typeMaps
            .Where(x => x.MaxDepth == 0 || x.MaxDepth > MaxDepth)
            .Select(x => $"{x.SourceType.Name} -> {x.DestinationType.Name}")
            .ShouldBeEmpty();
    }

    [Theory]
    [InlineData(typeof(TaskItem), typeof(TaskDto))]
    [InlineData(typeof(List<TaskItem>), typeof(List<TaskDto>))]
    [InlineData(typeof(CreateUpdateTaskDto), typeof(TaskItem))]
    [InlineData(typeof(TaskComment), typeof(TaskCommentDto))]
    [InlineData(typeof(TaskAttachment), typeof(TaskAttachmentDto))]
    [InlineData(typeof(TaskChecklistItem), typeof(TaskChecklistItemDto))]
    public void Gorev_eslemeleri_AutoMapperda_degil_Mapperlyde(Type source, Type destination)
    {
        GetRequiredService<IConfigurationProvider>().Internal().GetAllTypeMaps()
            .ShouldNotContain(x => x.SourceType == source && x.DestinationType == destination);
        ServiceProvider.GetService(typeof(IAbpMapperlyMapper<,>).MakeGenericType(source, destination)).ShouldNotBeNull();
    }

    /// <summary>Sınırsız özyineleme bu derinlikte yığını taşırıp test sürecini düşürür.</summary>
    [Fact]
    public void Yuz_bin_duzeyli_zincir_tekil_ve_liste_eslemesinde_sureci_cokertmez()
    {
        var root = BuildSubTaskChain(100_000);
        var all = new List<TaskItem>();
        for (var current = root; current != null; current = current.SubTasks.FirstOrDefault())
        {
            all.Add(current);
        }

        var mapper = GetRequiredService<IObjectMapper>();

        NestingDepth(mapper.Map<TaskItem, TaskDto>(root)).ShouldBe(MaxDepth);

        var dtos = mapper.Map<List<TaskItem>, List<TaskDto>>(all);
        dtos.Count.ShouldBe(all.Count);
        dtos.Max(NestingDepth).ShouldBe(MaxDepth);
    }

    /// <summary>Derinlik sayacı çağrıya özeldir: aynı eşleyiciyi paylaşan istekler birbirinin sayacını tüketmez.</summary>
    [Fact]
    public void Es_zamanli_eslemeler_birbirinin_derinligini_bozmaz()
    {
        var mapper = new TaskItemToTaskDtoMapper();
        var root = BuildSubTaskChain(60);

        var depths = new int[200];
        Parallel.For(0, depths.Length, i => depths[i] = NestingDepth(mapper.Map(root)));

        depths.ShouldAllBe(x => x == 60);
    }

    [Fact]
    public void Cok_derin_alt_gorev_zinciri_sinirda_kesilir()
    {
        var root = BuildSubTaskChain(500); // sınırsız olsa 500 düzey iner

        var dto = GetRequiredService<IObjectMapper>().Map<TaskItem, TaskDto>(root);

        NestingDepth(dto).ShouldBeLessThanOrEqualTo(MaxDepth);
        NestingDepth(dto).ShouldBeGreaterThan(3); // sığ kısım yine eşlenir
    }

    [Fact]
    public void Siradan_alt_gorev_agaci_kesilmeden_eslenir()
    {
        var root = NewTask("kök");
        foreach (var child in new[] { NewTask("a", root), NewTask("b", root) })
        {
            root.SubTasks.Add(child);
            child.SubTasks.Add(NewTask(child.Title + "1", child));
            child.SubTasks.Add(NewTask(child.Title + "2", child));
        }

        var dto = GetRequiredService<IObjectMapper>().Map<TaskItem, TaskDto>(root);

        CountNodes(dto).ShouldBe(7);
        NestingDepth(dto).ShouldBe(3);
    }

    private static TaskItem NewTask(string title, TaskItem? parent = null)
        => new(Guid.NewGuid(), title, parentTaskId: parent?.Id, now: DateTime.UtcNow);

    private static TaskItem BuildSubTaskChain(int depth)
    {
        var root = NewTask("kök");
        var current = root;
        for (var i = 1; i < depth; i++)
        {
            var child = NewTask("alt " + i, current);
            current.SubTasks.Add(child);
            current = child;
        }

        return root;
    }

    /// <summary>Tek çocuklu zincirde kök dahil kaç düzey var (kesilen yerde çocuk boş ya da null olur).</summary>
    private static int NestingDepth(TaskDto? dto)
    {
        var depth = 0;
        for (var current = dto; current != null; current = current.SubTasks?.FirstOrDefault())
        {
            depth++;
        }

        return depth;
    }

    private static int CountNodes(TaskDto dto)
        => 1 + dto.SubTasks.Sum(CountNodes);
}
