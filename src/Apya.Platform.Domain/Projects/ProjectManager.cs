using System;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Projects;

/// <summary>
/// Domain Service responsible for creating and validating Project entities.
/// REV-GAP001: All fields are set before the entity leaves this service.
/// </summary>
public class ProjectManager : DomainService
{
    /// <summary>
    /// Creates a fully initialized Project entity.
    /// All domain rules are enforced within the entity's constructor and domain methods.
    /// </summary>
    public Task<Project> CreateAsync(
        Guid? grantId,
        string name,
        string code,
        string description,
        decimal totalBudget = 0,
        decimal hourlyRate = 0,
        string currency = "TRY",
        string? purpose = null,
        string? targetAudience = null,
        string? activities = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        Guid? customerId = null,
        Guid? categoryId = null,
        Guid? overrideTenantId = null)
    {
        // Host admin başka bir tenant adına proje oluşturabilir (overrideTenantId).
        // Normal tenant kullanıcısı için CurrentTenant.Id kullanılır.
        var effectiveTenantId = overrideTenantId ?? CurrentTenant.Id;

        var project = new Project(
            GuidGenerator.Create(),
            effectiveTenantId,
            grantId,
            name,
            code,
            description,
            totalBudget,
            hourlyRate,
            currency,
            purpose,
            targetAudience,
            activities,
            startDate,
            endDate,
            customerId,
            categoryId
        );

        return Task.FromResult(project);
    }

    /// <summary>
    /// Faz 3 · Kapalı projeye görev/finans yazımını reddeder. Proje kimliği boşsa (bağımsız
    /// kayıt) ya da proje bulunamazsa sessiz geçer — varlık/kiracı kontrolü çağıranın işidir.
    /// Kiracı süzgeci kapatılarak okunur: host bir kiracının kaydını yazarken de kilit geçerli.
    /// </summary>
    public async Task EnsureOpenAsync(Guid? projectId)
    {
        if (!projectId.HasValue) return;

        var repository = LazyServiceProvider.LazyGetRequiredService<IRepository<Project, Guid>>();
        var dataFilter = LazyServiceProvider.LazyGetRequiredService<IDataFilter>();
        Project? project;
        using (dataFilter.Disable<IMultiTenant>())
        {
            project = await repository.FindAsync(projectId.Value, includeDetails: false);
        }

        project?.EnsureOpenForWrites();
    }
}
