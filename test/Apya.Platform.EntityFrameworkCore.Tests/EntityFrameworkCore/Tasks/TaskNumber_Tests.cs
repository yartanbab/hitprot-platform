using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Tasks;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Local;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Tasks;

/// <summary>
/// SÖZLEŞME: görev kodu (GRV-N) kiracı içinde TEKİLDİR ve hiçbir zaman yeniden verilmez.
///
/// <para>12-06 ölçümü: bir kurumda tek Excel içe aktarmasında açılan 57 görevin hepsi GRV-1,
/// sonrakinde 95 görevin hepsi GRV-2 almıştı. İki neden vardı: (1) aynı unit of work'te kaydedilmemiş
/// görevler MAX sorgusuna görünmüyordu, (2) MAX silinmiş görevleri saymıyordu → silinen en büyük
/// numara yeniden veriliyordu. Ayrıca taslak onayı, yapay zekâ üretimi ve hibe dönüşümü numara hiç
/// atamıyordu ("GRV-—").</para>
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class TaskNumber_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly TaskManager _taskManager;
    private readonly ITaskAppService _taskAppService;
    private readonly IRepository<TaskItem, Guid> _taskRepository;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILocalEventBus _localEventBus;

    public TaskNumber_Tests()
    {
        _taskManager = GetRequiredService<TaskManager>();
        _taskAppService = GetRequiredService<ITaskAppService>();
        _taskRepository = GetRequiredService<IRepository<TaskItem, Guid>>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
        _localEventBus = GetRequiredService<ILocalEventBus>();
    }

    private TaskItem NewTask(string title = "Numara") =>
        new(Guid.NewGuid(), title, tenantId: _currentTenant.Id, now: DateTime.Now);

    [Fact]
    public Task Ayni_unit_of_workte_kaydedilmemis_gorevler_farkli_numara_alir()
        => WithUnitOfWorkAsync(async () =>
        {
            var numbers = new int[5];
            for (var i = 0; i < numbers.Length; i++)
            {
                var task = NewTask();
                task.AssignNumber(await _taskManager.GetNextNumberAsync());
                await _taskRepository.InsertAsync(task); // autoSave YOK — içe aktarmanın durumu
                numbers[i] = task.Number;
            }

            numbers.Distinct().Count().ShouldBe(numbers.Length);
            numbers.ShouldBe(numbers.OrderBy(n => n).ToArray());
        });

    [Fact]
    public async Task Tek_istekte_acilan_gorevler_farkli_kod_alir()
    {
        // Excel içe aktarma: CreateAsync çağrıları tek dış UoW'a katılır.
        var codes = await WithUnitOfWorkAsync(async () =>
        {
            var a = await _taskAppService.CreateAsync(new CreateUpdateTaskDto { Title = "İçe aktarılan 1", StartDate = DateTime.Today });
            var b = await _taskAppService.CreateAsync(new CreateUpdateTaskDto { Title = "İçe aktarılan 2", StartDate = DateTime.Today });
            var c = await _taskAppService.CreateAsync(new CreateUpdateTaskDto { Title = "İçe aktarılan 3", StartDate = DateTime.Today });
            return new[] { a.Number, b.Number, c.Number };
        });

        codes.ShouldAllBe(n => n > 0);
        codes.Distinct().Count().ShouldBe(3);
    }

    [Fact]
    public async Task Silinen_gorevin_numarasi_yeniden_verilmez()
    {
        var deletedNumber = await WithUnitOfWorkAsync(async () =>
        {
            var task = NewTask("Silinecek");
            task.AssignNumber(await _taskManager.GetNextNumberAsync());
            await _taskRepository.InsertAsync(task, autoSave: true);
            await _taskRepository.DeleteAsync(task, autoSave: true); // soft delete
            return task.Number;
        });

        var next = await WithUnitOfWorkAsync(() => _taskManager.GetNextNumberAsync());

        next.ShouldBeGreaterThan(deletedNumber);
    }

    [Fact]
    public async Task Onaylanan_taslaktan_acilan_gorev_numara_alir()
    {
        var draftId = Guid.NewGuid();
        var title = "Taslaktan görev " + draftId.ToString("N")[..6];

        await WithUnitOfWorkAsync(() => _localEventBus.PublishAsync(new DraftApprovedEto
        {
            DraftId = draftId,
            Title = title,
            TenantId = _currentTenant.Id,
        }));

        var task = await WithUnitOfWorkAsync(() => _taskRepository.FirstAsync(t => t.Title == title));
        task.Number.ShouldBeGreaterThan(0);
    }

    // 12-11 kararı (APL-1172): tekillik veritabanında da korunur — SİLİNMİŞ görevler dahil.
    // Kiracı bağlamında: host'ta TenantId NULL ve SQLite/Postgres tekil indekste NULL'ları
    // ayrık sayar (yalnız SQL Server host'u da kilitler, bkz. PlatformDbContext notu).
    [Fact]
    public async Task Silinmis_gorevin_numarasi_veritabaninda_da_tekildir()
    {
        using var _ = _currentTenant.Change(Guid.NewGuid());

        var number = await WithUnitOfWorkAsync(async () =>
        {
            var task = NewTask("Silinen sahip");
            task.AssignNumber(await _taskManager.GetNextNumberAsync());
            await _taskRepository.InsertAsync(task, autoSave: true);
            await _taskRepository.DeleteAsync(task, autoSave: true); // soft delete
            return task.Number;
        });

        await Should.ThrowAsync<DbUpdateException>(() => WithUnitOfWorkAsync(async () =>
        {
            var duplicate = NewTask("Aynı numara");
            duplicate.AssignNumber(number); // MAX+1'i atlayan bir yol aynı kodu vermeye kalkarsa
            await _taskRepository.InsertAsync(duplicate, autoSave: true);
        }));
    }

    // Number = 0 (henüz numara almamış) indeksin süzgecinin dışında: birden çok olabilir.
    [Fact]
    public Task Numarasiz_gorevler_tekil_indekse_takilmaz()
        => WithUnitOfWorkAsync(async () =>
        {
            await _taskRepository.InsertAsync(NewTask("Numarasız 1"), autoSave: true);
            await _taskRepository.InsertAsync(NewTask("Numarasız 2"), autoSave: true);
        });
}
