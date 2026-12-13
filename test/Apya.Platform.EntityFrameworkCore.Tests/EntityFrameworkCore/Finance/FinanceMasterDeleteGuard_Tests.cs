using System;
using System.Threading.Tasks;
using Apya.Platform.CashAccounts;
using Apya.Platform.CashMovements;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Finance;

/// <summary>
/// Hareketi olan kasa silinmez; pasife alınır. (Cari silme koruması Faz 6a'da Cari ekranıyla kalktı.)
///
/// <para>İkisi de varsayılan silmeyle açıktı. Silinen kaydı gösteren satırlar (fatura, cari
/// hareket, gider, gelir, proje, kasa hareketi) yerinde kalıyordu: mizan silinen carinin
/// bakiyesini ve silinen kasanın hareketlerini toplamaya devam ediyor, ama o tutarın kime ya da
/// hangi kasaya ait olduğu hiçbir ekrandan okunamıyordu.</para>
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class FinanceMasterDeleteGuard_Tests : PlatformEntityFrameworkCoreTestBase
{
    private static readonly Guid Tenant = Guid.Parse("55550000-cccc-4000-8000-000000000093");

    private readonly ICashAccountAppService _cashAccountAppService;
    private readonly IRepository<CashAccount, Guid> _cashAccountRepository;
    private readonly IRepository<CashMovement, Guid> _cashMovementRepository;
    private readonly ICurrentTenant _currentTenant;

    public FinanceMasterDeleteGuard_Tests()
    {
        _cashAccountAppService = GetRequiredService<ICashAccountAppService>();
        _cashAccountRepository = GetRequiredService<IRepository<CashAccount, Guid>>();
        _cashMovementRepository = GetRequiredService<IRepository<CashMovement, Guid>>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    private Task InTenantAsync(Func<Task> action) => WithUnitOfWorkAsync(async () =>
    {
        using (_currentTenant.Change(Tenant))
        {
            await action();
        }
    });

    private async Task<Guid> CreateCashAccountAsync(int movementCount)
    {
        var accountId = Guid.NewGuid();
        await InTenantAsync(async () =>
        {
            await _cashAccountRepository.InsertAsync(
                new CashAccount(accountId, "Silme Koruması Kasası", currency: "TRY", tenantId: Tenant), autoSave: true);
            for (var i = 0; i < movementCount; i++)
            {
                await _cashMovementRepository.InsertAsync(
                    new CashMovement(Guid.NewGuid(), accountId, CashMovementDirection.In, 100m, DateTime.Today,
                        tenantId: Tenant),
                    autoSave: true);
            }
        });
        return accountId;
    }

    [Fact]
    public async Task Hareketi_Olan_Kasa_Silinmez()
    {
        var accountId = await CreateCashAccountAsync(movementCount: 2);

        await InTenantAsync(async () =>
        {
            var ex = await Should.ThrowAsync<BusinessException>(
                async () => await _cashAccountAppService.DeleteAsync(accountId));
            ex.Code.ShouldBe(PlatformDomainErrorCodes.CashAccountInUse);
            ex.Data["MovementCount"].ShouldBe(2);
        });

        await InTenantAsync(async () =>
            (await _cashAccountRepository.FindAsync(accountId)).ShouldNotBeNull());
    }

    [Fact]
    public async Task Hareketi_Olmayan_Kasa_Silinir()
    {
        var accountId = await CreateCashAccountAsync(movementCount: 0);

        await InTenantAsync(async () => await _cashAccountAppService.DeleteAsync(accountId));

        await InTenantAsync(async () =>
            (await _cashAccountRepository.FindAsync(accountId)).ShouldBeNull());
    }
}
