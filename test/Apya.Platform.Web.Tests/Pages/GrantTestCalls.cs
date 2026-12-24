using System;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;

namespace Apya.Platform.Pages;

/// <summary>
/// "Açık çağrı" isteyen testin KENDİ çağrısı. Katalog tohumundaki son başvuru tarihleri sabittir; ilk açık
/// tohum çağrısını alan test, o tarih geçince düşer. Burada tarih koşulan güne göre kurulur.
/// </summary>
internal static class GrantTestCalls
{
    /// <summary>Ana sistemin kataloğuna, son başvurusu 30 gün sonra olan yayında bir çağrı ekler.</summary>
    public static async Task<GrantCall> InsertOpenCallAsync(IServiceProvider services)
    {
        using var uow = services.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);

        var grant = await services.GetRequiredService<IRepository<Grant, Guid>>().InsertAsync(
            new Grant(Guid.NewGuid(), "Açık Program " + Guid.NewGuid().ToString("N")[..6], "Test Kurumu", 0m, 40)
            {
                Description = "Testin kurduğu program."
            }, autoSave: true);

        var call = new GrantCall(Guid.NewGuid(), grant.Id, "Test dönemi", GrantCallStatus.Acik);
        call.SetSchedule(openDate: null, deadline: DateTime.Now.Date.AddDays(30));
        await services.GetRequiredService<IRepository<GrantCall, Guid>>().InsertAsync(call, autoSave: true);

        await uow.CompleteAsync();
        return call;
    }
}
