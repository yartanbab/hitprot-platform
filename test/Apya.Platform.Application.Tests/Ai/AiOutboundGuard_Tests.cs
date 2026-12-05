using System;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Xunit;
using Apya.Platform.Ai;
using Apya.Platform.Ai.Security;
using Apya.Platform.Consents;

namespace Apya.Platform.Tests.Application.Ai;

/// <summary>
/// Yapay zekâ kapısı (Faz 5): rızasız kurumun isteği sağlayıcıya HİÇ gitmez; host muaf; kişisel veri
/// maskelenip yanıtta geri konur; "Belgeden doldur" kapsamı maskelemeden muaf ama rızadan değil.
/// </summary>
public class AiOutboundGuard_Tests
{
    private readonly ICurrentTenant _currentTenant = Substitute.For<ICurrentTenant>();
    private readonly AiTransferConsentChecker _consent =
        Substitute.For<AiTransferConsentChecker>(Substitute.For<IRepository<ConsentRecord, Guid>>());
    private readonly AiOutboundGuard _sut;

    private string? _sentSystem;
    private string? _sentUser;
    private int _calls;

    public AiOutboundGuard_Tests()
    {
        _sut = new AiOutboundGuard(_currentTenant, _consent);
    }

    private Task<AiCompletionResult> Send(string system, string user)
    {
        _calls++;
        _sentSystem = system;
        _sentUser = user;
        return Task.FromResult(new AiCompletionResult
        {
            Response = "Yanıt: " + user,
            InputTokens = 10,
            OutputTokens = 5,
            Duration = TimeSpan.FromSeconds(1)
        });
    }

    private Guid GivenTenant(bool consent)
    {
        var tenantId = Guid.NewGuid();
        _currentTenant.Id.Returns(tenantId);
        _consent.IsGrantedAsync(tenantId).Returns(consent);
        return tenantId;
    }

    [Fact]
    public async Task Rizasiz_kurumun_istegi_saglayiciya_gitmez()
    {
        GivenTenant(consent: false);

        var exception = await Should.ThrowAsync<AiProviderException>(() => _sut.RunAsync("sistem", "mesaj", Send));

        exception.Code.ShouldBe(PlatformDomainErrorCodes.AiTransferConsentRequired);
        _calls.ShouldBe(0);
    }

    [Fact]
    public async Task Host_isi_rizadan_muaf()
    {
        _currentTenant.Id.Returns((Guid?)null);

        var result = await _sut.RunAsync("sistem", "mesaj", Send);

        result.Response.ShouldBe("Yanıt: mesaj");
        await _consent.DidNotReceive().IsGrantedAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task Kisisel_veri_maskelenir_yanitta_geri_konur()
    {
        GivenTenant(consent: true);

        var result = await _sut.RunAsync(
            "Kurum: info@firma.com",
            "info@firma.com adresine ve 0532 123 45 67 numarasına yaz.",
            Send);

        _sentSystem.ShouldBe("Kurum: [E-POSTA-1]");
        _sentUser.ShouldBe("[E-POSTA-1] adresine ve [TELEFON-1] numarasına yaz.");
        result.Response.ShouldBe("Yanıt: info@firma.com adresine ve 0532 123 45 67 numarasına yaz.");
        result.InputTokens.ShouldBe(10);
        result.OutputTokens.ShouldBe(5);
    }

    [Fact]
    public async Task Muafiyet_kapsaminda_maskelenmez_ama_riza_yine_aranir()
    {
        GivenTenant(consent: true);
        using (PersonalDataMask.Suppress())
        {
            await _sut.RunAsync("sistem", "IBAN TR33 0006 1005 1978 6457 8413 26", Send);
        }
        _sentUser.ShouldBe("IBAN TR33 0006 1005 1978 6457 8413 26");

        GivenTenant(consent: false);
        using (PersonalDataMask.Suppress())
        {
            await Should.ThrowAsync<AiProviderException>(() => _sut.RunAsync("sistem", "mesaj", Send));
        }
    }
}
