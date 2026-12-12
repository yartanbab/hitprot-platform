using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.ProjectBudgets;
using Apya.Platform.ProjectBudgets.Dtos;
using Apya.Platform.Projects;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.ProjectBudgets;

/// <summary>
/// Bütçe kayıtları PROJENİN kiracısına aittir, kaydı açan oturumunkine değil. Host kiracının
/// projesine kalem, dilim ya da revizyon eklediğinde kayıt kiracısız doğuyor ve kiracı kendi
/// bütçesinde onu göremiyordu.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class BudgetTenantOwnership_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly IProjectBudgetAppService _budget;
    private readonly ICurrentTenant _currentTenant;

    public BudgetTenantOwnership_Tests()
    {
        _budget = GetRequiredService<IProjectBudgetAppService>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    private async Task<(Guid TenantId, Guid ProjectId)> SeedAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var tenant = await GetRequiredService<ITenantManager>().CreateAsync("butce-sahibi-" + suffix);
        await GetRequiredService<ITenantRepository>().InsertAsync(tenant, autoSave: true);

        var project = new Project(Guid.NewGuid(), tenant.Id, null, "Bütçe sahibi " + suffix, "PRJ-BS-" + suffix, "");
        using (_currentTenant.Change(tenant.Id))
        {
            await GetRequiredService<IRepository<Project, Guid>>().InsertAsync(project, autoSave: true);
        }

        return (tenant.Id, project.Id);
    }

    [Fact]
    public async Task Hostun_ekledigi_kalem_dilim_ve_revizyonu_kiraci_gorur()
    {
        var (tenantId, projectId) = await SeedAsync();

        _currentTenant.Id.ShouldBeNull("kayıtlar host oturumunda açılmalı");
        var line = await _budget.CreateLineAsync(projectId,
            new CreateUpdateBudgetLineDto { Code = "1", Name = "Personel", PlannedAmount = 100_000m });
        await _budget.CreateTrancheAsync(projectId, new CreateUpdateTrancheDto { PlannedAmount = 40_000m });
        await _budget.ApplyRevisionAsync(projectId, new ApplyBudgetRevisionDto
        {
            Reason = "Kurum kesintisi",
            Changes = new Dictionary<Guid, decimal> { [line.Id] = 90_000m }
        });

        using (_currentTenant.Change(tenantId))
        {
            (await _budget.GetLinesAsync(projectId)).Single().ApprovedAmount.ShouldBe(90_000m);
            (await _budget.GetTranchesAsync(projectId)).Single().PlannedAmount.ShouldBe(40_000m);
            (await _budget.GetRevisionsAsync(projectId)).Single().Lines.Count.ShouldBe(1);
        }
    }
}
