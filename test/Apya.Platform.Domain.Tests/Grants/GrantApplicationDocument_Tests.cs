using System;
using Shouldly;
using Volo.Abp;
using Xunit;
using Apya.Platform.Grants;

namespace Apya.Platform.Tests.Domain.Grants;

/// <summary>K23 · Gönderim kilidi: başvurunun kendi evrakı kilitli, sonradan eklenen ek evrak açık.</summary>
public class GrantApplicationDocument_Tests
{
    private static readonly DateTime SubmittedAt = new(2026, 12, 10, 14, 30, 0);

    private static GrantApplicationDocument NewDocument(DateTime createdAt, bool fromTemplate = false)
    {
        var document = new GrantApplicationDocument(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), fromTemplate ? Guid.NewGuid() : null, "Ek belge",
            GrantDocumentObligation.Kosullu, GrantPartyRole.Firma, requiresESignature: false, order: 0);
        typeof(GrantApplicationDocument).GetProperty(nameof(GrantApplicationDocument.CreationTime))!
            .SetValue(document, createdAt);
        return document;
    }

    [Fact]
    public void Gonderilmemis_Basvuruda_Evrak_Kilitli_Degildir()
    {
        var document = NewDocument(SubmittedAt);

        document.IsAddedAfterSubmission(null).ShouldBeFalse();
        Should.NotThrow(() => document.EnsureNotLocked(null));
    }

    [Fact]
    public void Gonderim_Aninda_Var_Olan_Evrak_Kilitlidir()
    {
        var document = NewDocument(SubmittedAt.AddMinutes(-1));

        Should.Throw<BusinessException>(() => document.EnsureNotLocked(SubmittedAt))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantApplicationLocked);
    }

    [Fact]
    public void Gonderimden_Sonra_Elle_Eklenen_Evrak_Aciktir()
    {
        var document = NewDocument(SubmittedAt.AddMinutes(1));

        document.IsAddedAfterSubmission(SubmittedAt).ShouldBeTrue();
        Should.NotThrow(() => document.EnsureNotLocked(SubmittedAt));
    }

    /// <summary>Programa sonradan eklenen şart gönderilmiş başvuruda da satır açar; o, başvuru evrakıdır.</summary>
    [Fact]
    public void Sablondan_Sonradan_Gelen_Evrak_Ek_Evrak_Sayilmaz()
        => NewDocument(SubmittedAt.AddDays(5), fromTemplate: true)
            .IsAddedAfterSubmission(SubmittedAt).ShouldBeFalse();

    /// <summary>Geçmişe dönük beyanda saat bilinmez: o gün eklenen evrak gönderimden önce sayılır.</summary>
    [Theory]
    [InlineData(10, 16, false)]
    [InlineData(11, 0, true)]
    public void Saatsiz_Beyanda_Gonderim_Gununun_Tamami_Kilitlidir(int day, int hour, bool additional)
        => NewDocument(new DateTime(2026, 12, day, hour, 0, 0))
            .IsAddedAfterSubmission(SubmittedAt.Date).ShouldBe(additional);
}
