using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// Kurumla imzalanan sözleşme ve ondan kurulacak projenin taslağı; dosya (başvuru) başına tektir
/// (<see cref="GrantContractManager"/>).
///
/// <para>🔴 Projenin TEK kaynağı sözleşmedir (K19): başvurudaki bütçe ve belgeler buraya taşınmaz.
/// Onaya kadar projeye hiçbir şey yazılmaz; onaylanan kayıt bir daha değişmez.</para>
/// </summary>
public class GrantContract : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid GrantApplicationId { get; private set; }
    public GrantContractStatus Status { get; private set; }

    public string? ContractNo { get; private set; }
    public DateTime? SignedOn { get; private set; }
    public DateTime? StartDate { get; private set; }
    public DateTime? EndDate { get; private set; }

    /// <summary>Sözleşmenin para birimi; proje de bununla açılır.</summary>
    public string Currency { get; private set; } = GrantCurrencies.Try;
    public decimal? TotalBudget { get; private set; }
    public decimal? GrantAmount { get; private set; }
    public decimal? SupportRatePercent { get; private set; }

    /// <summary>Sihirbazda kalınan adım (1…<see cref="GrantContractConsts.StepCount"/>).</summary>
    public int CurrentStep { get; private set; } = 1;

    public string? PlanJson { get; private set; }

    /// <summary>Kalem toplamı sözleşme toplamından farklıyken onaylayanın gerekçesi (K19c).</summary>
    public string? DifferenceReason { get; private set; }

    public DateTime? ApprovedAt { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public string? ApprovedByName { get; private set; }
    public GrantPartyRole? ApprovedByRole { get; private set; }

    public ICollection<GrantContractFile> Files { get; private set; } = new List<GrantContractFile>();

    protected GrantContract() { }

    internal GrantContract(Guid id, Guid? tenantId, Guid grantApplicationId, string? currency) : base(id)
    {
        TenantId = tenantId;
        GrantApplicationId = grantApplicationId;
        Currency = GrantCurrencies.Normalize(currency);
    }

    public GrantContractPlan GetPlan() => GrantContractPlan.Parse(PlanJson);

    /// <summary>Sözleşmenin destek oranı; yazılmamışsa hibe tutarının toplam bütçeye oranı.</summary>
    public decimal? GetSupportRate()
        => SupportRatePercent
           ?? (TotalBudget > 0 && GrantAmount is { } grant
               ? Math.Round(grant * 100m / TotalBudget.Value, 2, MidpointRounding.AwayFromZero)
               : null);

    /// <summary>Temel bilgiler. Taslakta eksik bırakılabilir; girilen değer ise geçerli olmalıdır.</summary>
    public void SetTerms(
        string? contractNo, DateTime? signedOn, DateTime? startDate, DateTime? endDate,
        string? currency, decimal? totalBudget, decimal? grantAmount, decimal? supportRatePercent)
    {
        EnsureEditable();
        if (endDate?.Date < startDate?.Date)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantContractScheduleInvalid);
        }
        if (totalBudget < 0 || grantAmount < 0 || grantAmount > totalBudget || supportRatePercent is < 0 or > 100)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantContractAmountInvalid);
        }

        ContractNo = Check.Length(contractNo?.Trim(), nameof(contractNo), GrantContractConsts.MaxContractNoLength);
        SignedOn = signedOn?.Date;
        StartDate = startDate?.Date;
        EndDate = endDate?.Date;
        Currency = GrantCurrencies.Normalize(currency);
        TotalBudget = totalBudget;
        GrantAmount = grantAmount;
        SupportRatePercent = supportRatePercent;
    }

    public void SetPlan(GrantContractPlan plan)
    {
        EnsureEditable();
        var normalized = plan.Normalize();
        normalized.EnsureConsistent();
        PlanJson = normalized.ToJson();
    }

    public void SetStep(int step)
    {
        EnsureEditable();
        CurrentStep = Math.Clamp(step, 1, GrantContractConsts.StepCount);
    }

    public GrantContractFile AddFile(
        Guid fileId, GrantContractFileKind kind, string storedFileName, string originalFileName, long sizeBytes, string uploaderName)
    {
        EnsureEditable();
        var file = new GrantContractFile(fileId, TenantId, Id, kind, storedFileName, originalFileName, sizeBytes, uploaderName);
        Files.Add(file);
        return file;
    }

    /// <summary>Çıkarılan dosyayı döndürür: diskteki kopyasını çağıran siler.</summary>
    public GrantContractFile RemoveFile(Guid fileId)
    {
        EnsureEditable();
        var file = Files.FirstOrDefault(f => f.Id == fileId)
                   ?? throw new EntityNotFoundException(typeof(GrantContractFile), fileId);
        Files.Remove(file);
        return file;
    }

    /// <summary>
    /// Planı onaylar; <see cref="Files"/> yüklenmiş olmalı. Eksik sözleşme bilgisi onayı durdurur; kalem
    /// toplamının sözleşme toplamını tutmaması durdurmaz, gerekçe ister (K19c).
    /// </summary>
    public void Approve(Guid userId, string userName, GrantPartyRole role, string? differenceReason, DateTime now)
    {
        EnsureEditable();
        if (Files.All(f => f.Kind != GrantContractFileKind.Sozlesme))
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantContractFileRequired);
        }
        if (StartDate == null || EndDate == null || TotalBudget is null or 0)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantContractTermsRequired);
        }

        var plan = GetPlan();
        plan.EnsureComplete();

        var isDifferent = plan.BudgetTotal != TotalBudget;
        if (isDifferent && string.IsNullOrWhiteSpace(differenceReason))
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantContractDifferenceReasonRequired)
                .WithData("PlanTotal", plan.BudgetTotal.ToString("N2"))
                .WithData("ContractTotal", TotalBudget.Value.ToString("N2"));
        }

        DifferenceReason = isDifferent
            ? Check.Length(differenceReason!.Trim(), nameof(differenceReason), GrantContractConsts.MaxDifferenceReasonLength)
            : null;
        ApprovedByName = Check.NotNullOrWhiteSpace(userName, nameof(userName), GrantContractConsts.MaxUserNameLength);
        ApprovedByUserId = userId;
        ApprovedByRole = role;
        ApprovedAt = now;
        Status = GrantContractStatus.Onaylandi;
    }

    private void EnsureEditable()
    {
        if (Status == GrantContractStatus.Onaylandi)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantContractLocked);
        }
    }
}
