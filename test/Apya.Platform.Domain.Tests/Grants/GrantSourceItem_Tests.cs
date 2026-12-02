using System;
using Shouldly;
using Xunit;
using Apya.Platform.Grants;

namespace Apya.Platform.Tests.Domain.Grants;

public class GrantSourceItem_Tests
{
    private static GrantSourceItem Pending() => new(
        Guid.NewGuid(), Guid.NewGuid(), " https://k.gov.tr/cagri ", "Destek çağrısı açıldı", GrantSourceItemState.Bekliyor, null);

    [Fact]
    public void Adres_kirpilir_ve_ozeti_adresten_turetilir()
    {
        var item = Pending();

        item.Url.ShouldBe("https://k.gov.tr/cagri");
        item.UrlHash.ShouldBe(GrantSourceItem.HashUrl("https://k.gov.tr/cagri"));
        item.UrlHash.Length.ShouldBe(64);
    }

    [Fact]
    public void Gecici_hata_deneme_sayisi_dolunca_hatali_olur()
    {
        var item = Pending();

        for (var i = 1; i < GrantSourceItem.MaxAttempts; i++)
        {
            item.RecordFailedAttempt("Sunucu 503 döndü.");
            item.State.ShouldBe(GrantSourceItemState.Bekliyor);
        }
        item.RecordFailedAttempt("Sunucu 503 döndü.");

        item.State.ShouldBe(GrantSourceItemState.Hatali);
        item.Attempts.ShouldBe(GrantSourceItem.MaxAttempts);
    }

    [Fact]
    public void Uzun_not_kolon_sinirina_kesilir()
    {
        var item = Pending();

        item.MarkNotGrant(new string('x', 1000));

        item.State.ShouldBe(GrantSourceItemState.HibeDegil);
        item.Note!.Length.ShouldBe(GrantSourceItem.MaxNoteLength);
    }
}
