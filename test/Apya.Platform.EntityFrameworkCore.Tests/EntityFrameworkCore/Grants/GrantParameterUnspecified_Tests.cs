using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Grants;

/// <summary>
/// "Duyuruda belirtilmemiş": host oranı/süreyi boş bırakıp işaretlerse yayın kapısı onu eksik saymaz;
/// değer girilince işaret kalkar ve kayıtta saklanmaz.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantParameterUnspecified_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly IGrantParameterAppService _service;
    private readonly IRepository<Grant, Guid> _grantRepository;

    public GrantParameterUnspecified_Tests()
    {
        _service = GetRequiredService<IGrantParameterAppService>();
        _grantRepository = GetRequiredService<IRepository<Grant, Guid>>();
    }

    private async Task<Guid> CreateGrantAsync()
    {
        var grant = new Grant(Guid.NewGuid(), "Belirtilmemiş Programı " + Guid.NewGuid().ToString("N")[..6], "Kurum", 0m, 0);
        await _grantRepository.InsertAsync(grant, autoSave: true);
        return grant.Id;
    }

    private static UpdateGrantParameterDto Input(int? rate, bool rateUnspecified, int? months, bool monthsUnspecified) => new()
    {
        Name = "Belirtilmemiş Programı",
        Issuer = "Kurum",
        Currency = "TRY",
        SupportRatePercent = rate,
        SupportRateUnspecified = rateUnspecified,
        ProjectDurationMonths = months,
        ProjectDurationUnspecified = monthsUnspecified,
        CriteriaTags = new List<GrantCriteriaTagDto> { new() { Kind = GrantCriteriaKind.Sektor, Value = "Yazılım" } }
    };

    [Fact]
    public async Task Bos_Alan_Isaretsizse_Eksik_Isaretliyse_Eksik_Degil()
    {
        var id = await CreateGrantAsync();

        var empty = await _service.UpdateAsync(id, Input(null, false, null, false));
        empty.MissingRequiredFields.ShouldContain(GrantPublishRequirements.FieldSupportRate);
        empty.MissingRequiredFields.ShouldContain(GrantPublishRequirements.FieldProjectDuration);

        var marked = await _service.UpdateAsync(id, Input(null, true, null, true));
        marked.MissingRequiredFields.ShouldBeEmpty();
        marked.SupportRateUnspecified.ShouldBeTrue();
        marked.ProjectDurationUnspecified.ShouldBeTrue();
    }

    [Fact]
    public async Task Deger_Girilince_Isaret_Saklanmaz()
    {
        var id = await CreateGrantAsync();

        var dto = await _service.UpdateAsync(id, Input(70, true, 12, true));

        dto.SupportRateUnspecified.ShouldBeFalse();
        dto.ProjectDurationUnspecified.ShouldBeFalse();
        (await _grantRepository.GetAsync(id)).SupportRateUnspecified.ShouldBeFalse();
    }
}
