using System;
using Shouldly;
using Volo.Abp;
using Xunit;
using Apya.Platform.Grants;

namespace Apya.Platform.Tests.Domain.Grants;

public class GrantCall_Tests
{
    [Fact]
    public void SetPeriod_Should_Throw_When_Blank()
    {
        var call = new GrantCall(Guid.NewGuid(), Guid.NewGuid(), "2025/1", GrantCallStatus.Acik);
        Assert.Throws<ArgumentException>(() => call.SetPeriod("  "));
    }

    [Fact]
    public void SetSchedule_Should_Throw_When_Deadline_Before_Open()
    {
        var call = new GrantCall(Guid.NewGuid(), Guid.NewGuid(), "2025/1", GrantCallStatus.Acik);
        var ex = Assert.Throws<BusinessException>(() =>
            call.SetSchedule(new DateTime(2025, 5, 10), new DateTime(2025, 5, 1)));
        ex.Code.ShouldBe(PlatformDomainErrorCodes.GrantCallScheduleInvalid);
    }

    [Fact]
    public void SetSchedule_Should_Accept_Valid_Range()
    {
        var call = new GrantCall(Guid.NewGuid(), Guid.NewGuid(), "2025/1", GrantCallStatus.Acik);
        call.SetSchedule(new DateTime(2025, 5, 1), new DateTime(2025, 6, 1));
        call.Deadline!.Value.ShouldBe(new DateTime(2025, 6, 1));
    }

    /* ─── Çağrı açık mı: durum + son başvuru tarihi (LIF-04 / LIF-05) ─── */

    private static readonly DateTime Today = new(2026, 10, 8, 14, 30, 0);

    private static GrantCall Call(GrantCallStatus status, DateTime? deadline)
    {
        var call = new GrantCall(Guid.NewGuid(), Guid.NewGuid(), "2026/1", status);
        call.SetSchedule(null, deadline);
        return call;
    }

    [Fact]
    public void Son_Tarihi_Olmayan_Acik_Cagri_Aciktir()
    {
        Call(GrantCallStatus.Acik, null).IsOpenOn(Today).ShouldBeTrue();
        Call(GrantCallStatus.Acik, null).IsPastDeadline(Today).ShouldBeFalse();
    }

    /// <summary>Son gün DAHİL: o günün saatinden bağımsız, gün bitene kadar açık.</summary>
    [Fact]
    public void Son_Gununde_Cagri_Hala_Aciktir()
    {
        Call(GrantCallStatus.Acik, Today.Date).IsOpenOn(Today).ShouldBeTrue();
        Call(GrantCallStatus.Acik, Today.Date.AddHours(9)).IsOpenOn(Today).ShouldBeTrue();
    }

    /// <summary>
    /// Tarihi geçen çağrı, otomatik kapanış çalışana kadar "Açık" durumda kalır; kural duruma
    /// güvenmez.
    /// </summary>
    [Fact]
    public void Son_Tarihi_Gecmis_Cagri_Durumu_Acik_Olsa_Da_Acik_Degildir()
    {
        var call = Call(GrantCallStatus.Acik, Today.Date.AddDays(-1));

        call.IsPastDeadline(Today).ShouldBeTrue();
        call.IsOpenOn(Today).ShouldBeFalse();
    }

    [Theory]
    [InlineData(GrantCallStatus.Taslak)]
    [InlineData(GrantCallStatus.Planlandi)]
    [InlineData(GrantCallStatus.Kapandi)]
    public void Yayinda_Olmayan_Cagri_Tarihi_Gecmese_De_Acik_Degildir(GrantCallStatus status)
    {
        Call(status, Today.Date.AddDays(30)).IsOpenOn(Today).ShouldBeFalse();
    }

    /// <summary>
    /// DOM-06: durum yalnız adlandırılmış geçişlerle değişir. Setter dışarı açılırsa serbest
    /// atama geri gelir ve "kim, ne niyetle değiştirdi" çağrı yerinde okunamaz.
    /// </summary>
    [Fact]
    public void Status_Disaridan_Atanamaz()
    {
        var setter = typeof(GrantCall).GetProperty(nameof(GrantCall.Status))!.SetMethod;

        setter.ShouldNotBeNull();
        setter.IsPublic.ShouldBeFalse();
    }

    [Fact]
    public void Publish_Taslagi_Aciga_Alir_Close_Kapatir()
    {
        var call = new GrantCall(Guid.NewGuid(), Guid.NewGuid(), "2025/1", GrantCallStatus.Taslak);

        call.Publish();
        call.Status.ShouldBe(GrantCallStatus.Acik);

        call.Close();
        call.Status.ShouldBe(GrantCallStatus.Kapandi);
    }

    [Fact]
    public void ChangeStatus_Hostun_Sectigi_Durumu_Yazar()
    {
        var call = new GrantCall(Guid.NewGuid(), Guid.NewGuid(), "2025/1", GrantCallStatus.Taslak);

        call.ChangeStatus(GrantCallStatus.Planlandi);

        call.Status.ShouldBe(GrantCallStatus.Planlandi);
    }

    /* ─── "Yeni" rozeti: yayından son 7 gün (Makro haber akışıyla aynı pencere) ─── */

    private static GrantCall Opened(DateTime? openDate, DateTime creationTime)
    {
        var call = new GrantCall(Guid.NewGuid(), Guid.NewGuid(), "2026/1", GrantCallStatus.Acik);
        call.SetSchedule(openDate, null);
        typeof(GrantCall).GetProperty(nameof(GrantCall.CreationTime))!.SetValue(call, creationTime);
        return call;
    }

    [Fact]
    public void Son_Yedi_Gunde_Acilan_Cagri_Yenidir()
    {
        Opened(Today.Date, Today.AddDays(-30)).IsNewOn(Today).ShouldBeTrue();
        // Sınır dahil: tam 7 gün önce açılan hâlâ yeni, 8 gün önce açılan değil.
        Opened(Today.Date.AddDays(-GrantCall.NewWithinDays), Today.AddDays(-30)).IsNewOn(Today).ShouldBeTrue();
        Opened(Today.Date.AddDays(-GrantCall.NewWithinDays - 1), Today.AddDays(-30)).IsNewOn(Today).ShouldBeFalse();
    }

    /// <summary>Açılış tarihi oluşturulmaya göre önceliklidir: eski kayıt yeniden yayına alındıysa yenidir.</summary>
    [Fact]
    public void Acilis_Tarihi_Olusturulmadan_Onceliklidir()
    {
        Opened(Today.Date.AddDays(-1), Today.AddDays(-90)).IsNewOn(Today).ShouldBeTrue();
        Opened(Today.Date.AddDays(-20), Today.AddDays(-1)).IsNewOn(Today).ShouldBeFalse();
    }

    [Fact]
    public void Acilis_Tarihi_Yoksa_Olusturulma_Tarihine_Bakilir()
    {
        Opened(null, Today.AddDays(-2)).IsNewOn(Today).ShouldBeTrue();
        Opened(null, Today.AddDays(-10)).IsNewOn(Today).ShouldBeFalse();
    }
}
