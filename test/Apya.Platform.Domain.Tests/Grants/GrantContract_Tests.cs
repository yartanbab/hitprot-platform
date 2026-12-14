using System;
using System.Linq;
using Shouldly;
using Volo.Abp;
using Xunit;
using Apya.Platform.Grants;

namespace Apya.Platform.Tests.Domain.Grants;

/// <summary>Sözleşme kaydının ve proje planı taslağının kuralları.</summary>
public class GrantContract_Tests
{
    private static readonly DateTime Now = new(2026, 12, 14, 9, 0, 0);

    private static GrantContract NewContract(string? currency = "EUR") => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), currency);

    private static GrantContractPlanBudgetLine Line(string key, decimal amount, string? parent = null, decimal? grant = null)
        => new() { Key = key, ParentKey = parent, Name = "Kalem " + key, Amount = amount, GrantAmount = grant };

    private static GrantContractPlan Plan(params GrantContractPlanBudgetLine[] lines) => new() { BudgetLines = lines };

    /// <summary>Onaya hazır: sözleşme dosyası, tarihler, 100.000'lik toplam ve aynı tutarda tek kalem.</summary>
    private static GrantContract Ready(GrantContractPlan? plan = null)
    {
        var contract = NewContract();
        contract.AddFile(Guid.NewGuid(), GrantContractFileKind.Sozlesme, "a.pdf", "sozlesme.pdf", 10, "Ayşe");
        contract.SetTerms("ÖRNEK-1", null, new DateTime(2027, 9, 1), new DateTime(2029, 8, 31), "EUR", 100_000m, 80_000m, 80m);
        contract.SetPlan(plan ?? Plan(Line("1", 100_000m)));
        return contract;
    }

    private static void Approve(GrantContract contract, string? reason = null)
        => contract.Approve(Guid.NewGuid(), "Ayşe", GrantPartyRole.Firma, reason, Now);

    private static void ShouldFail(string code, Action action) => Should.Throw<BusinessException>(action).Code.ShouldBe(code);

    [Fact]
    public void Hazir_Plan_Onaylanir_Ve_Bir_Daha_Degismez()
    {
        var contract = Ready();

        Approve(contract);

        contract.Status.ShouldBe(GrantContractStatus.Onaylandi);
        contract.ApprovedAt.ShouldBe(Now);
        contract.ApprovedByRole.ShouldBe(GrantPartyRole.Firma);
        contract.ApprovedByName.ShouldBe("Ayşe");

        const string locked = PlatformDomainErrorCodes.GrantContractLocked;
        ShouldFail(locked, () => contract.SetTerms(null, null, null, null, "TRY", null, null, null));
        ShouldFail(locked, () => contract.SetPlan(new GrantContractPlan()));
        ShouldFail(locked, () => contract.SetStep(1));
        ShouldFail(locked, () => contract.AddFile(Guid.NewGuid(), GrantContractFileKind.Diger, "b.pdf", "ek.pdf", 1, "Ayşe"));
        ShouldFail(locked, () => contract.RemoveFile(contract.Files.Single().Id));
        ShouldFail(locked, () => Approve(contract));
    }

    [Fact]
    public void Imzali_Sozlesme_Yuklenmeden_Onaylanmaz()
    {
        var contract = Ready();
        contract.RemoveFile(contract.Files.Single().Id);
        contract.AddFile(Guid.NewGuid(), GrantContractFileKind.ButceEki, "b.pdf", "ek-2.pdf", 10, "Ayşe");

        ShouldFail(PlatformDomainErrorCodes.GrantContractFileRequired, () => Approve(contract));
        contract.Status.ShouldBe(GrantContractStatus.Taslak);
    }

    [Fact]
    public void Tarih_Ya_Da_Toplam_Eksikse_Onaylanmaz()
    {
        var contract = Ready();
        contract.SetTerms(null, null, new DateTime(2027, 9, 1), null, "EUR", 100_000m, null, null);
        ShouldFail(PlatformDomainErrorCodes.GrantContractTermsRequired, () => Approve(contract));

        contract.SetTerms(null, null, new DateTime(2027, 9, 1), new DateTime(2028, 9, 1), "EUR", 0m, null, null);
        ShouldFail(PlatformDomainErrorCodes.GrantContractTermsRequired, () => Approve(contract));
    }

    /// <summary>K19c: toplam farkı onayı durdurmaz, gerekçe ister; fark yoksa yazılan gerekçe saklanmaz.</summary>
    [Fact]
    public void Toplam_Farki_Gerekceyle_Onaylanir()
    {
        var contract = Ready(Plan(Line("1", 60_000m), Line("2", 49_000m)));

        ShouldFail(PlatformDomainErrorCodes.GrantContractDifferenceReasonRequired, () => Approve(contract, "  "));
        Approve(contract, " Ek protokolle artırıldı. ");
        contract.DifferenceReason.ShouldBe("Ek protokolle artırıldı.");

        var equal = Ready();
        Approve(equal, "gereksiz");
        equal.DifferenceReason.ShouldBeNull();
    }

    /// <summary>Alt kalem de kendi tutarını taşır; toplam proje bütçesi gibi bütün satırların toplamıdır.</summary>
    [Fact]
    public void Toplam_Alt_Kalemleri_De_Sayar()
        => Approve(Ready(Plan(Line("1", 40_000m), Line("1.1", 60_000m, parent: "1"))));

    [Fact]
    public void Yarim_Taslak_Kaydedilir_Ama_Onaylanmaz()
    {
        var contract = Ready(new GrantContractPlan());
        ShouldFail(PlatformDomainErrorCodes.GrantContractBudgetRequired, () => Approve(contract));

        contract.SetPlan(Plan(Line("1", 100_000m) with { Name = "  " }));
        ShouldFail(PlatformDomainErrorCodes.BudgetLineNameRequired, () => Approve(contract));

        contract.SetPlan(Plan(Line("1", 100_000m)) with { WorkSteps = [new GrantContractPlanWorkStep { Key = "s" }] });
        ShouldFail(PlatformDomainErrorCodes.WorkStepNameRequired, () => Approve(contract));

        contract.SetPlan(Plan(Line("1", 100_000m)) with { Tasks = [new GrantContractPlanTask { Key = "t" }] });
        ShouldFail(PlatformDomainErrorCodes.TaskTitleRequired, () => Approve(contract));
    }

    [Fact]
    public void Taslak_Saklanip_Aynen_Okunur()
    {
        var source = new GrantContractPlanSource(Guid.NewGuid(), 3, 61, "Uzman desteği 45.000");
        var contract = NewContract();
        contract.SetPlan(new GrantContractPlan
        {
            BudgetLines = [Line("1", 10.005m, grant: 8m) with { Name = " Uzman desteği ", Source = source }],
            WorkSteps = [new GrantContractPlanWorkStep { Key = "s", Name = "Analiz", StartDate = new DateTime(2027, 10, 1, 14, 0, 0) }],
            Tasks = [new GrantContractPlanTask { Key = "t", Title = "Anket", WorkStepKey = "s", BudgetLineKey = "1" }]
        });

        contract.PlanJson!.ShouldContain("Uzman desteği", customMessage: "Türkçe harfler kaçışsız yazılır");
        var plan = contract.GetPlan();
        var line = plan.BudgetLines.Single();
        line.Name.ShouldBe("Uzman desteği");
        line.Amount.ShouldBe(10.01m, "tutar kuruşa yuvarlanır");
        line.GrantAmount.ShouldBe(8m);
        line.Source.ShouldBe(source);
        plan.WorkSteps.Single().StartDate.ShouldBe(new DateTime(2027, 10, 1), "gün saklanır, saat değil");
        plan.Tasks.Single().WorkStepKey.ShouldBe("s");
        plan.Tasks.Single().BudgetLineKey.ShouldBe("1");
    }

    [Fact]
    public void Bagi_Kopuk_Taslak_Kaydedilmez()
    {
        var contract = NewContract();
        const string invalid = PlatformDomainErrorCodes.GrantContractPlanInvalid;

        ShouldFail(invalid, () => contract.SetPlan(Plan(Line("1", 1m), Line("1", 2m))));
        ShouldFail(invalid, () => contract.SetPlan(Plan(Line("1", 1m, parent: "yok"))));
        ShouldFail(invalid, () => contract.SetPlan(new GrantContractPlan { Tasks = [new GrantContractPlanTask { Key = "t", WorkStepKey = "yok" }] }));
        ShouldFail(invalid, () => contract.SetPlan(new GrantContractPlan { Tasks = [new GrantContractPlanTask { Key = "t", BudgetLineKey = "yok" }] }));
        contract.PlanJson.ShouldBeNull();
    }

    /// <summary>Proje bütçesi dört düzeye izin verir; kendine dönen ağaç da aynı kuralla yakalanır.</summary>
    [Fact]
    public void Kalem_Agaci_Dort_Duzeyi_Asamaz_Ve_Kendine_Donemez()
    {
        var contract = NewContract();
        var four = new[] { Line("1", 1m), Line("2", 1m, "1"), Line("3", 1m, "2"), Line("4", 1m, "3") };
        contract.SetPlan(Plan(four));

        const string parent = PlatformDomainErrorCodes.BudgetLineParentInvalid;
        ShouldFail(parent, () => contract.SetPlan(Plan([.. four, Line("5", 1m, "4")])));
        ShouldFail(parent, () => contract.SetPlan(Plan(Line("1", 1m, "2"), Line("2", 1m, "1"))));
    }

    [Fact]
    public void Gecersiz_Tutar_Tarih_Ve_Satir_Sayisi_Reddedilir()
    {
        var contract = NewContract();

        ShouldFail(PlatformDomainErrorCodes.BudgetLineAmountInvalid, () => contract.SetPlan(Plan(Line("1", -1m))));
        ShouldFail(PlatformDomainErrorCodes.BudgetLineGrantAmountInvalid, () => contract.SetPlan(Plan(Line("1", 10m, grant: 11m))));
        ShouldFail(PlatformDomainErrorCodes.WorkStepScheduleInvalid, () => contract.SetPlan(new GrantContractPlan
        {
            WorkSteps = [new GrantContractPlanWorkStep { Key = "s", Name = "A", StartDate = new DateTime(2027, 2, 1), EndDate = new DateTime(2027, 1, 1) }]
        }));
        ShouldFail(PlatformDomainErrorCodes.GrantContractTooManyRows, () => contract.SetPlan(new GrantContractPlan
        {
            Tasks = Enumerable.Range(0, GrantContractConsts.MaxTasks + 1).Select(i => new GrantContractPlanTask { Key = "t" + i }).ToList()
        }));
    }

    [Fact]
    public void Sozlesme_Bilgileri_Dogrulanir()
    {
        var contract = NewContract("eur");
        contract.Currency.ShouldBe("EUR");

        ShouldFail(PlatformDomainErrorCodes.GrantContractScheduleInvalid,
            () => contract.SetTerms(null, null, new DateTime(2027, 2, 1), new DateTime(2027, 1, 1), "EUR", null, null, null));

        const string amount = PlatformDomainErrorCodes.GrantContractAmountInvalid;
        ShouldFail(amount, () => contract.SetTerms(null, null, null, null, "EUR", -1m, null, null));
        ShouldFail(amount, () => contract.SetTerms(null, null, null, null, "EUR", 10m, 11m, null));
        ShouldFail(amount, () => contract.SetTerms(null, null, null, null, "EUR", null, null, 101m));

        // Yarım bilgi taslakta kalabilir.
        contract.SetTerms(" NO-1 ", null, null, null, "USD", null, 5m, null);
        contract.ContractNo.ShouldBe("NO-1");
        contract.Currency.ShouldBe("USD");
    }

    /// <summary>Sonucu güncellenmeden kabul edilmiş itiraz da kabuldür (LIF-10 öncesi kayıtlar).</summary>
    [Fact]
    public void Karar_Kabul_Mu()
    {
        GrantDecision Decision(GrantDecisionOutcome outcome)
            => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), outcome, Now, null, null);

        foreach (var outcome in Enum.GetValues<GrantDecisionOutcome>())
        {
            Decision(outcome).IsPositive.ShouldBe(outcome != GrantDecisionOutcome.Reddedildi);
        }

        var appealed = Decision(GrantDecisionOutcome.Reddedildi);
        appealed.SubmitAppeal(Now);
        appealed.IsPositive.ShouldBeFalse();
        appealed.ResolveAppeal(accepted: true);
        appealed.IsPositive.ShouldBeTrue();
    }
}
