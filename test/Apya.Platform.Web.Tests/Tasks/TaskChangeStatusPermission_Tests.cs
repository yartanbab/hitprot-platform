using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Apya.Platform.Permissions;
using Apya.Platform.Projects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Tasks;

/// <summary>
/// S08 · Durum değiştiren uçlar (UpdateStatus, Cancel, kanban taşıma) Tasks.ChangeStatus ister;
/// tam düzenleme formu yalnız Tasks.Edit istediği için durum oradan izinsiz değiştirilebiliyordu.
/// Artık form yolu da durum değişince ChangeStatus arar; durum aynı kalırsa düzenleme serbest.
///
/// <para>Barındırıcı yalnız Tasks.ChangeStatus iznini reddeder.</para>
/// </summary>
public class TaskChangeStatusPermission_Tests : PlatformWebTestBase
{
    private static readonly Guid Me = Guid.NewGuid();

    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);
        var deny = new DenyPermissionsAuthorizationService(PlatformPermissions.Tasks.ChangeStatus);
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationService>(deny));
        services.Replace(ServiceDescriptor.Singleton<IAbpAuthorizationService>(deny));
    }

    private IDisposable AsMe() => GetRequiredService<ICurrentPrincipalAccessor>().Change(new ClaimsPrincipal(
        new ClaimsIdentity(new[]
        {
            new Claim(AbpClaimTypes.UserId, Me.ToString()),
            new Claim(AbpClaimTypes.UserName, "durum-izni-yok")
        }, "Test")));

    private async Task<(Guid ProjectId, Guid MyTaskId)> SeedAsync()
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var code = "CS-" + Guid.NewGuid().ToString("N")[..6];
        var users = GetRequiredService<IIdentityUserRepository>();
        if (await users.FindAsync(Me) == null)
        {
            await users.InsertAsync(new IdentityUser(Me, "ben-" + code.ToLowerInvariant(), code.ToLowerInvariant() + "@ben.test"), autoSave: true);
        }

        var projectId = Guid.NewGuid();
        await GetRequiredService<IRepository<Project, Guid>>()
            .InsertAsync(new Project(projectId, null, null, "Durum " + code, code, "test"), autoSave: true);

        var task = new TaskItem(Guid.NewGuid(), "Benim görevim", projectId, startDate: DateTime.Today);
        ObjectHelper.TrySetProperty(task, t => t.CreatorId, () => Me);
        await GetRequiredService<IRepository<TaskItem, Guid>>().InsertAsync(task, autoSave: true);

        await uow.CompleteAsync();
        return (projectId, task.Id);
    }

    [Fact]
    public async Task Durum_izni_olmadan_formdan_durum_degistirilemez_diger_alanlar_duzenlenebilir()
    {
        var (projectId, myTaskId) = await SeedAsync();
        var tasks = GetRequiredService<ITaskAppService>();

        using (AsMe())
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => tasks.UpdateAsync(myTaskId, new CreateUpdateTaskDto
            {
                Title = "Benim görevim", ProjectId = projectId, StartDate = DateTime.Today,
                Status = TaskStatus.Done
            }));

            // Durum aynı (Yapılacak) kaldıkça başlık değişikliği Edit ile yeterli.
            var updated = await tasks.UpdateAsync(myTaskId, new CreateUpdateTaskDto
            {
                Title = "Yeni başlık", ProjectId = projectId, StartDate = DateTime.Today,
                Status = TaskStatus.Todo
            });
            updated.Title.ShouldBe("Yeni başlık");
            updated.Status.ShouldBe(TaskStatus.Todo);
        }
    }
}
