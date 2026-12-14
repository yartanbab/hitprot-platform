using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Grants;

/// <summary>Sözleşme kaydı yalnız kabul kararından sonra açılır, dosya başına tektir ve kurumundur.</summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantContractManager_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly GrantContractManager _manager;
    private readonly IRepository<GrantContract, Guid> _contracts;
    private readonly IRepository<GrantApplication, Guid> _applications;
    private readonly ICurrentTenant _currentTenant;

    public GrantContractManager_Tests()
    {
        _manager = GetRequiredService<GrantContractManager>();
        _contracts = GetRequiredService<IRepository<GrantContract, Guid>>();
        _applications = GetRequiredService<IRepository<GrantApplication, Guid>>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    private async Task<GrantApplication> CreateApplicationAsync(GrantDecisionOutcome? outcome)
    {
        var grant = new Grant(Guid.NewGuid(), "Sözleşme Programı", "Kurum", 1_000_000m, minMatchScore: 0);
        await GetRequiredService<IRepository<Grant, Guid>>().InsertAsync(grant, autoSave: true);
        var call = new GrantCall(Guid.NewGuid(), grant.Id, "2026/1", GrantCallStatus.Acik);
        await GetRequiredService<IRepository<GrantCall, Guid>>().InsertAsync(call, autoSave: true);
        var tenant = await GetRequiredService<ITenantManager>().CreateAsync("Sözleşmeli " + Guid.NewGuid().ToString("N")[..6]);
        await GetRequiredService<ITenantRepository>().InsertAsync(tenant, autoSave: true);

        using (_currentTenant.Change(tenant.Id))
        {
            var application = new GrantApplication(Guid.NewGuid(), tenant.Id, call.Id);
            await _applications.InsertAsync(application, autoSave: true);
            if (outcome.HasValue)
            {
                await GetRequiredService<IRepository<GrantDecision, Guid>>().InsertAsync(new GrantDecision(
                    Guid.NewGuid(), tenant.Id, application.Id, outcome.Value, new DateTime(2026, 12, 1), null, null), autoSave: true);
            }
            return application;
        }
    }

    [Fact]
    public async Task Kabul_Karari_Yoksa_Acilmaz()
    {
        foreach (var outcome in new GrantDecisionOutcome?[] { null, GrantDecisionOutcome.Reddedildi })
        {
            var application = await CreateApplicationAsync(outcome);
            await WithUnitOfWorkAsync(async () =>
                (await Should.ThrowAsync<BusinessException>(() => _manager.StartAsync(application, "TRY")))
                    .Code.ShouldBe(PlatformDomainErrorCodes.GrantContractDecisionRequired));
        }
    }

    /// <summary>Danışman host bağlamında açar; kayıt yine kurumun olur, yoksa kurum kendi sözleşmesini göremezdi.</summary>
    [Fact]
    public async Task Danisman_Acinca_Kayit_Kurumundur_Ve_Ikinci_Kez_Acilmaz()
    {
        var application = await CreateApplicationAsync(GrantDecisionOutcome.Onaylandi);
        _currentTenant.Id.ShouldBeNull();

        GrantContract contract = null!;
        await WithUnitOfWorkAsync(async () => contract = await _manager.StartAsync(application, "EUR"));
        contract.TenantId.ShouldBe(application.TenantId);
        contract.Currency.ShouldBe("EUR");

        await WithUnitOfWorkAsync(async () =>
            (await _manager.StartAsync(application, "USD")).Id.ShouldBe(contract.Id));
        using (_currentTenant.Change(application.TenantId))
        {
            (await _contracts.GetCountAsync()).ShouldBe(1);
        }
    }

    [Fact]
    public async Task Projesi_Kurulmus_Dosyada_Acilmaz()
    {
        var application = await CreateApplicationAsync(GrantDecisionOutcome.Onaylandi);
        application.LinkToProject(Guid.NewGuid());

        (await Should.ThrowAsync<BusinessException>(() => _manager.StartAsync(application, "TRY")))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantApplicationAlreadyConverted);
    }

    /// <summary>
    /// 🔴 Onay "imzalı sözleşme var mı" sorusunu dosyalardan yanıtlar: kayıt dosyasız yüklenseydi her onay
    /// reddedilirdi. Plan ve dosya gerçek veritabanından geri okunur.
    /// </summary>
    [Fact]
    public async Task Kayit_Dosyalari_Ve_Planiyla_Geri_Okunur_Ve_Onaylanir()
    {
        var application = await CreateApplicationAsync(GrantDecisionOutcome.Onaylandi);

        await WithUnitOfWorkAsync(async () =>
        {
            var contract = await _manager.StartAsync(application, "EUR");
            using (_currentTenant.Change(application.TenantId))
            {
                contract.AddFile(Guid.NewGuid(), GrantContractFileKind.Sozlesme, "a.pdf", "sozlesme.pdf", 10, "Ayşe");
                contract.SetTerms("NO-1", null, new DateTime(2027, 9, 1), new DateTime(2029, 8, 31), "EUR", 100m, 80m, 80m);
                contract.SetPlan(new GrantContractPlan { BudgetLines = [new GrantContractPlanBudgetLine { Key = "1", Name = "Personel", Amount = 100m }] });
                await _contracts.UpdateAsync(contract, autoSave: true);
            }
        });

        await WithUnitOfWorkAsync(async () =>
        {
            var contract = await _manager.StartAsync(application, null);
            contract.Files.Single().OriginalFileName.ShouldBe("sozlesme.pdf");
            contract.GetPlan().BudgetLines.Single().Name.ShouldBe("Personel");
            contract.Approve(Guid.NewGuid(), "Danışman", GrantPartyRole.Danisman, null, new DateTime(2026, 12, 14));
            using (_currentTenant.Change(application.TenantId))
            {
                await _contracts.UpdateAsync(contract, autoSave: true);
            }
        });

        using (_currentTenant.Change(application.TenantId))
        {
            (await _contracts.GetAsync(c => c.GrantApplicationId == application.Id)).Status.ShouldBe(GrantContractStatus.Onaylandi);
        }
    }
}
