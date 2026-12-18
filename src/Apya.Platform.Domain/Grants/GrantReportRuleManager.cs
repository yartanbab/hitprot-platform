using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Apya.Platform.Grants;

/// <summary>Programın rapor kurallarının yazma kapısı. Sıra 0'dan başlar ve boşluksuz kalır.</summary>
public class GrantReportRuleManager : DomainService
{
    private readonly IRepository<GrantReportRule, Guid> _ruleRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<GrantProgramFile, Guid> _fileRepo;

    public GrantReportRuleManager(
        IRepository<GrantReportRule, Guid> ruleRepo, IRepository<Grant, Guid> grantRepo, IRepository<GrantProgramFile, Guid> fileRepo)
    {
        _ruleRepo = ruleRepo;
        _grantRepo = grantRepo;
        _fileRepo = fileRepo;
    }

    /// <summary>Yeni kural listenin sonuna eklenir.</summary>
    public async Task<GrantReportRule> AddAsync(Guid grantId, GrantReportRuleValues values)
    {
        // Künye merkezin kataloğudur; kiracının kendi programının künyesi yoktur.
        if (!await _grantRepo.AnyAsync(g => g.Id == grantId && g.TenantId == null))
        {
            throw new EntityNotFoundException(typeof(Grant), grantId);
        }
        await EnsureTemplateAsync(grantId, values.TemplateFileSeriesId);

        var count = await _ruleRepo.CountAsync(r => r.GrantId == grantId);
        return await _ruleRepo.InsertAsync(new GrantReportRule(GuidGenerator.Create(), grantId, count, values), autoSave: true);
    }

    public async Task UpdateAsync(Guid grantId, Guid ruleId, GrantReportRuleValues values)
    {
        var rule = await GetRuleAsync(grantId, ruleId);
        await EnsureTemplateAsync(grantId, values.TemplateFileSeriesId);
        rule.Set(values);
        await _ruleRepo.UpdateAsync(rule, autoSave: true);
    }

    /// <summary>Kural bir üste ya da alta geçer; uçtaysa bir şey olmaz.</summary>
    public async Task MoveAsync(Guid grantId, Guid ruleId, bool up)
    {
        var rules = await GetRulesAsync(grantId);
        var index = rules.FindIndex(r => r.Id == ruleId);
        if (index < 0) { throw new EntityNotFoundException(typeof(GrantReportRule), ruleId); }

        var target = up ? index - 1 : index + 1;
        if (target < 0 || target >= rules.Count) { return; }
        (rules[index], rules[target]) = (rules[target], rules[index]);
        await RenumberAsync(rules);
    }

    public async Task RemoveAsync(Guid grantId, Guid ruleId)
    {
        await _ruleRepo.DeleteAsync(await GetRuleAsync(grantId, ruleId), autoSave: true);
        await RenumberAsync(await GetRulesAsync(grantId));
    }

    /// <summary>Şablon bu programın güncel bir dosyası olmalı; başka programın dosyası bağlanamaz.</summary>
    private async Task EnsureTemplateAsync(Guid grantId, Guid? seriesId)
    {
        if (seriesId is { } id && !await _fileRepo.AnyAsync(f => f.GrantId == grantId && f.SeriesId == id && f.IsCurrent))
        {
            throw new EntityNotFoundException(typeof(GrantProgramFile), id);
        }
    }

    private async Task<GrantReportRule> GetRuleAsync(Guid grantId, Guid ruleId) =>
        await _ruleRepo.FirstOrDefaultAsync(r => r.Id == ruleId && r.GrantId == grantId)
        ?? throw new EntityNotFoundException(typeof(GrantReportRule), ruleId);

    private async Task<List<GrantReportRule>> GetRulesAsync(Guid grantId) =>
        (await _ruleRepo.GetListAsync(r => r.GrantId == grantId)).OrderBy(r => r.Order).ToList();

    private async Task RenumberAsync(List<GrantReportRule> rules)
    {
        var changed = rules.Where((r, i) => r.Order != i).ToList();
        for (var i = 0; i < rules.Count; i++) { rules[i].Order = i; }
        if (changed.Count > 0) { await _ruleRepo.UpdateManyAsync(changed, autoSave: true); }
    }
}
