using System;
using Apya.Platform.Grants;
using Shouldly;
using Xunit;

namespace Apya.Platform.Tests.Domain.Grants;

/// <summary>
/// Yayın kapısı: boş oran/süre eksiktir; "duyuruda belirtilmemiş" işareti onu bilinçli cevaba çevirir.
/// </summary>
public class GrantPublishRequirements_Tests
{
    private static Grant Program(int? rate = 60, int? months = 12)
        => new(Guid.NewGuid(), "Program", "Kurum", 0m, 0) { SupportRatePercent = rate, ProjectDurationMonths = months };

    [Fact]
    public void Dolu_Program_Eksiksizdir()
        => GrantPublishRequirements.FindMissing(Program(), criteriaTagCount: 1).ShouldBeEmpty();

    [Fact]
    public void Bos_Oran_Ve_Sure_Eksik_Sayilir()
    {
        var missing = GrantPublishRequirements.FindMissing(Program(rate: null, months: null), 1);

        missing.ShouldContain(GrantPublishRequirements.FieldSupportRate);
        missing.ShouldContain(GrantPublishRequirements.FieldProjectDuration);
    }

    [Fact]
    public void Belirtilmemis_Isareti_Bos_Alani_Eksik_Saymaz()
    {
        var grant = Program(rate: null, months: null);
        grant.SupportRateUnspecified = true;
        grant.ProjectDurationUnspecified = true;

        GrantPublishRequirements.FindMissing(grant, 1).ShouldBeEmpty();
    }

    [Fact]
    public void Isaret_Etiket_Sartini_Gevsetmez()
    {
        var grant = Program(rate: null);
        grant.SupportRateUnspecified = true;

        GrantPublishRequirements.FindMissing(grant, criteriaTagCount: 0)
            .ShouldBe(new[] { GrantPublishRequirements.FieldCriteriaTags });
    }

    [Fact]
    public void Deger_Girilince_Isaret_Kalkar()
    {
        var grant = Program(rate: 40, months: null);
        grant.SupportRateUnspecified = true;
        grant.ProjectDurationUnspecified = true;

        grant.ClearUnspecifiedWhenValued();

        grant.SupportRateUnspecified.ShouldBeFalse();
        grant.ProjectDurationUnspecified.ShouldBeTrue();
    }
}
