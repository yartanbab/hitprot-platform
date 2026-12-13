using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Shouldly;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// Kasa silme reddi kullanıcıya ham hata koduyla değil, ne yapacağını söyleyen Türkçe
/// metinle ulaşır (kodun <c>tr.json</c> karşılığı yoksa ABP kodu olduğu gibi basar).
/// </summary>
public class FinanceDeleteGuardMessages_Tests : PlatformWebTestBase
{
    [Fact]
    public void Kasa_Silme_Reddi_Kullaniciya_Turkce_Metinle_Ulasir()
    {
        using (CultureHelper.Use("tr"))
        {
            var info = GetRequiredService<IExceptionToErrorInfoConverter>().Convert(
                new BusinessException(PlatformDomainErrorCodes.CashAccountInUse).WithData("MovementCount", 4), _ => { });

            info.Message.ShouldNotBeNull();
            info.Message.ShouldNotContain("Platform:CashAccount", Case.Sensitive);
            info.Message.ShouldContain("4 hareket");
            info.Message.ShouldContain("pasife alın");
        }
    }
}
