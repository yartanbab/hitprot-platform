using System;
using System.Collections.Generic;
using System.Linq;
using Shouldly;
using Volo.Abp;
using Xunit;
using Apya.Platform.Grants;

namespace Apya.Platform.Tests.Domain.Grants;

/// <summary>Belgeden okunan önerinin temizlenmesi ve sırayla (önce bütçe, sonra görevler) onaylanması.</summary>
public class GrantContractProposal_Tests
{
    private static readonly DateTime Now = new(2026, 12, 22, 9, 0, 0);

    private static readonly IReadOnlyList<FirmDocumentPage> Pages =
    [
        new(1, "Sözleşme No: 2026-417"),
        new(4, "1. Personel giderleri   300.000,00\n1.1 Araştırmacı 200.000,00\n2. Makine alımı 300.000,00")
    ];

    private static GrantContractPlanSource From(string? excerpt, int? page = 4, int confidence = 90)
        => new(Guid.Empty, page, confidence, excerpt);

    private static GrantContractPlanBudgetLine Line(string key, decimal amount, string? parent = null, decimal? grant = null, string? excerpt = "2. Makine alımı")
        => new() { Key = key, ParentKey = parent, Name = "Kalem " + key, Amount = amount, GrantAmount = grant, Source = From(excerpt) };

    private static GrantContractPlanTask Work(string key, string? step = null, string? line = null)
        => new() { Key = key, Title = "Görev " + key, WorkStepKey = step, BudgetLineKey = line, Source = From("2. Makine alımı") };

    private static GrantContractProposal Clean(GrantContractProposal raw, string prefix = "ai-") =>
        GrantContractProposalCleaner.Clean(raw, Guid.NewGuid(), prefix, Pages);

    private static GrantContractProposal Lines(params GrantContractPlanBudgetLine[] lines) => new() { BudgetLines = lines };

    private static GrantContract Contract(out Guid fileId, GrantContractProposal proposal)
    {
        var contract = new GrantContract(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "TRY");
        fileId = AddRead(contract, proposal);
        return contract;
    }

    private static Guid AddRead(GrantContract contract, GrantContractProposal proposal)
    {
        var file = contract.AddFile(Guid.NewGuid(), GrantContractFileKind.Sozlesme, "a.pdf", "sozlesme.pdf", 10, "Ayşe");
        contract.RequestFileRead(file.Id, Guid.NewGuid(), Now);
        file.CompleteRead(proposal, 4, false);
        return file.Id;
    }

    private static void ShouldFail(string code, Action action) => Should.Throw<BusinessException>(action).Code.ShouldBe(code);

    /// <summary>Belgede üst kalemin karşısında ara toplam yazar: düşülmezse aynı para iki kez sayılırdı.</summary>
    [Fact]
    public void Ara_toplam_ust_kalemden_dusulur_toplam_belgedekiyle_ayni_kalir()
    {
        var clean = Clean(Lines(
            Line("b1", 300_000m, grant: 200_000m), Line("b2", 200_000m, "b1", 150_000m), Line("b3", 100_000m, "b1", 50_000m), Line("b4", 300_000m)));

        clean.BudgetLines.Select(l => (l.Key, l.ParentKey, l.Amount)).ShouldBe(
            [("ai-b1", null, 0m), ("ai-b2", "ai-b1", 200_000m), ("ai-b3", "ai-b1", 100_000m), ("ai-b4", null, 300_000m)]);
        clean.BudgetLines.Sum(l => l.Amount).ShouldBe(600_000m);
        clean.BudgetLines[0].GrantAmount.ShouldBeNull();
        clean.BudgetLines[1].GrantAmount.ShouldBe(150_000m);
    }

    /// <summary>Belgede olandan derin ağaç yukarı alınır; tutar düşümü belgedeki ağaca göre yapılır.</summary>
    [Fact]
    public void Cok_derin_agac_yukari_alinir_tutar_cift_sayilmaz()
    {
        var clean = Clean(Lines(
            Line("a", 100m), Line("b", 100m, "a"), Line("c", 100m, "b"), Line("d", 100m, "c"), Line("e", 100m, "d")));

        clean.BudgetLines.Sum(l => l.Amount).ShouldBe(100m);
        clean.BudgetLines.Single(l => l.Key == "ai-e").ParentKey.ShouldBe("ai-c");
        Should.NotThrow(() => new GrantContractPlan { BudgetLines = clean.BudgetLines }.EnsureConsistent());
    }

    [Fact]
    public void Bozuk_yanit_taslaga_alinabilir_hale_gelir()
    {
        var raw = new GrantContractProposal
        {
            Terms = new GrantContractProposalTerms
            {
                ContractNo = " 2026-417 ", StartDate = Now, EndDate = Now.AddDays(-1), Currency = "eur",
                TotalBudget = 100m, GrantAmount = 200m, SupportRatePercent = 750m
            },
            // Alt kalem üstünden önce gelir, üstünün üstü listede yok; x ile y birbirinin üstü.
            BudgetLines =
            [
                Line("c", 10m, "p"), Line("p", 10m, "yok"), Line("x", 5m, "y"), Line("y", 5m, "x"),
                Line("c", 99m), Line("eksi", -5m), Line("adsiz", 5m) with { Name = " " }
            ],
            WorkSteps = [new() { Key = "s1", Name = "Hazırlık", StartDate = Now, EndDate = Now.AddDays(-3) }],
            Tasks = [Work("t1", "s1", "p"), Work("t2", "yok", "eksi")]
        };

        var clean = Clean(raw);

        clean.BudgetLines.Select(l => l.Key).ShouldBe(["ai-c", "ai-p", "ai-x", "ai-y"]);
        clean.BudgetLines[0].ParentKey.ShouldBe("ai-p");
        clean.BudgetLines[1].ParentKey.ShouldBeNull();
        clean.WorkSteps.Single().EndDate.ShouldBeNull();
        (clean.Tasks[0].WorkStepKey, clean.Tasks[0].BudgetLineKey).ShouldBe(("ai-s1", "ai-p"));
        (clean.Tasks[1].WorkStepKey, clean.Tasks[1].BudgetLineKey).ShouldBe((null, null));
        clean.Terms.ShouldBe(new GrantContractProposalTerms { ContractNo = "2026-417", Currency = "EUR", TotalBudget = 100m });
        Should.NotThrow(() => new GrantContractPlan
        {
            BudgetLines = clean.BudgetLines, WorkSteps = clean.WorkSteps, Tasks = clean.Tasks
        }.EnsureConsistent());
    }

    [Fact]
    public void Belgede_bulunmayan_alinti_kanit_sayilmaz_sayfa_duzeltilir()
    {
        var clean = Clean(Lines(
            Line("b1", 1m) with { Source = From("1.  Personel giderleri 300.000,00", page: 9) },
            Line("b2", 1m) with { Source = From("Uydurma satır 5.000", page: 4, confidence: 95) }));

        clean.BudgetLines[0].Source!.Page.ShouldBe(4);
        clean.BudgetLines[0].Source!.Confidence.ShouldBe(90);
        clean.BudgetLines[1].Source!.Excerpt.ShouldBeNull();
        clean.BudgetLines[1].Source!.Confidence.ShouldBe(GrantContractProposalCleaner.UnverifiedConfidence);
    }

    [Fact]
    public void Once_butce_sonra_gorevler_onaylanir()
    {
        var contract = Contract(out var fileId, Clean(new GrantContractProposal
        {
            BudgetLines = [Line("b1", 100m), Line("b2", 50m)],
            WorkSteps = [new() { Key = "s1", Name = "Hazırlık" }],
            Tasks = [Work("t1", "s1", "b1"), Work("t2", "s1", "b2")]
        }));
        contract.SetPlan(new GrantContractPlan { BudgetLines = [Line("n1", 5m)] });
        contract.GetPlan().BudgetLines.Count.ShouldBe(1, "öneri kendiliğinden taslağa geçmez");

        ShouldFail(PlatformDomainErrorCodes.GrantContractBudgetProposalFirst,
            () => contract.DecideProposal(fileId, GrantContractProposalSection.Gorevler, ["ai-t1"]));

        contract.DecideProposal(fileId, GrantContractProposalSection.Butce, ["ai-b1"]);
        contract.GetPlan().BudgetLines.Select(l => l.Key).ShouldBe(["n1", "ai-b1"], "elle girilen kalem korunur");

        contract.DecideProposal(fileId, GrantContractProposalSection.Gorevler, ["ai-t1", "ai-t2"]);
        var plan = contract.GetPlan();
        plan.WorkSteps.ShouldBeEmpty();
        plan.Tasks.Select(t => (t.Key, t.WorkStepKey, t.BudgetLineKey)).ShouldBe([("ai-t1", null, "ai-b1"), ("ai-t2", null, null)]);

        ShouldFail(PlatformDomainErrorCodes.GrantContractProposalDecided,
            () => contract.DecideProposal(fileId, GrantContractProposalSection.Butce, ["ai-b2"]));
        contract.Files.Single().GetProposal()!.Pending.ShouldBeEmpty();
    }

    /// <summary>Bütçe eki ayrı dosyadadır: sözleşmenin görevleri onun kalemleri karara bağlanmadan açılmaz.</summary>
    [Fact]
    public void Baska_dosyanin_bekleyen_kalemleri_de_gorevleri_durdurur_reddetmek_yeter()
    {
        var contract = Contract(out var fileId, Clean(new GrantContractProposal { Tasks = [Work("t1")] }));
        var annex = AddRead(contract, Clean(Lines(Line("b1", 1m)), "ek-"));

        ShouldFail(PlatformDomainErrorCodes.GrantContractBudgetProposalFirst,
            () => contract.DecideProposal(fileId, GrantContractProposalSection.Gorevler, ["ai-t1"]));

        contract.DecideProposal(annex, GrantContractProposalSection.Butce, []);
        contract.DecideProposal(fileId, GrantContractProposalSection.Gorevler, ["ai-t1"]);
        contract.GetPlan().BudgetLines.ShouldBeEmpty();
        contract.GetPlan().Tasks.Count.ShouldBe(1);
    }

    [Fact]
    public void Alinmayan_ust_kalemin_alti_en_yakin_uste_baglanir()
    {
        var contract = Contract(out var fileId, Clean(Lines(Line("a", 3m), Line("b", 2m, "a"), Line("c", 1m, "b"))));

        contract.DecideProposal(fileId, GrantContractProposalSection.Butce, ["ai-a", "ai-c"]);

        contract.GetPlan().BudgetLines.Single(l => l.Key == "ai-c").ParentKey.ShouldBe("ai-a");
    }

    [Fact]
    public void Sozlesme_bilgileri_yalniz_bos_alanlari_doldurur()
    {
        var contract = Contract(out var fileId, new GrantContractProposal
        {
            Terms = new GrantContractProposalTerms { ContractNo = "BELGE", EndDate = Now, Currency = "EUR", TotalBudget = 500m }
        });
        contract.SetTerms("ELLE", null, null, null, "TRY", null, null, null);

        contract.DecideProposal(fileId, GrantContractProposalSection.Bilgiler, ["terms"]);

        (contract.ContractNo, contract.EndDate, contract.Currency, contract.TotalBudget).ShouldBe(("ELLE", Now.Date, "EUR", 500m));
    }

    [Fact]
    public void Okuma_okunurken_ve_okunduktan_sonra_yeniden_istenmez_yarida_kalan_istenir()
    {
        var contract = new GrantContract(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "TRY");
        var file = contract.AddFile(Guid.NewGuid(), GrantContractFileKind.Sozlesme, "a.pdf", "sozlesme.pdf", 10, "Ayşe");
        contract.RequestFileRead(file.Id, Guid.NewGuid(), Now);

        ShouldFail(PlatformDomainErrorCodes.GrantContractReadNotAllowed, () => contract.RequestFileRead(file.Id, Guid.NewGuid(), Now.AddMinutes(1)));
        Should.NotThrow(() => contract.RequestFileRead(file.Id, Guid.NewGuid(), Now.AddMinutes(11)));

        file.FailRead(GrantContractFileReadStatus.Hata, "kod");
        file.CanRequestRead(Now).ShouldBeTrue();
        file.GetProposal().ShouldBeNull();
        contract.RequestFileRead(file.Id, Guid.NewGuid(), Now);
        file.CompleteRead(new GrantContractProposal(), 1, false);
        file.CanRequestRead(Now.AddDays(1)).ShouldBeFalse();
    }
}
