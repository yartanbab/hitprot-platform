using System;
using System.Linq;
using Apya.Platform.Assistant;
using Shouldly;
using Xunit;

namespace Apya.Platform.Application.Tests.Assistant;

/// <summary>Kayıt sorusunun çözümlenmesi (APL-1272): sorulan yan, tür ve ad.</summary>
public class AssistantRecordQuestion_Tests
{
    [Theory]
    [InlineData("Kapadokya projesi ne durumda", "project", AssistantAspect.Status, "kapadokya")]
    [InlineData("kapadokya nasıl gidiyor", null, AssistantAspect.Status, "kapadokya")]
    [InlineData("Kapadokya projesinin bütçesi ne kadar", "project", AssistantAspect.Budget, "kapadokya")]
    [InlineData("Kapadokya'ya ne kadar harcandı", null, AssistantAspect.Budget, "kapadokya")]
    [InlineData("kapadokya projesinin geciken görevleri", "project", AssistantAspect.Tasks, "kapadokya")]
    [InlineData("kapadokya projesi ne zaman bitiyor", "project", AssistantAspect.Deadline, "kapadokya")]
    [InlineData("Logo tasarımı görevi kimde", "task", AssistantAspect.Assignee, "logo")]
    [InlineData("FTR-2026-014 faturası ödendi mi", "invoice", AssistantAspect.Payment, "ftr")]
    [InlineData("kapadokya projesi", "project", null, "kapadokya")]
    public void Kayit_sorusu_cozulur(string text, string? kind, AssistantAspect? aspect, string name)
    {
        var question = AssistantRecordQuestion.Parse(text).ShouldNotBeNull();

        question.IsFollowUp.ShouldBeFalse();
        question.Kind.ShouldBe(kind);
        question.Aspect.ShouldBe(aspect);
        question.Names[0].Folded.ShouldStartWith(name);
        question.SearchTerms.ShouldNotBeEmpty();
    }

    [Theory]
    [InlineData("bütçesi ne kadar", AssistantAspect.Budget)]
    [InlineData("onun bütçesi", AssistantAspect.Budget)]
    [InlineData("peki görevleri", AssistantAspect.Tasks)]
    [InlineData("ne kadar harcandı", AssistantAspect.Budget)]
    [InlineData("ne zaman bitiyor", AssistantAspect.Deadline)]
    [InlineData("kimler çalışıyor", AssistantAspect.Assignee)]
    [InlineData("bu proje ne durumda", AssistantAspect.Status)]
    [InlineData("geciken görevleri var mı", AssistantAspect.Tasks)]
    public void Takip_sorusu_taninir(string text, AssistantAspect aspect)
    {
        var question = AssistantRecordQuestion.Parse(text).ShouldNotBeNull();

        question.IsFollowUp.ShouldBeTrue();
        question.Aspect.ShouldBe(aspect);
    }

    /// <summary>Genel ve "benim" soruları hazır cevaplara kalır.</summary>
    [Theory]
    [InlineData("bütçe")]
    [InlineData("görevler")]
    [InlineData("geciken görevlerim")]
    [InlineData("projelerim ne durumda")]
    [InlineData("başvurularım ne durumda")]
    [InlineData("riskli proje var mı")]
    [InlineData("bütçesi nasıl girilir")]
    [InlineData("faturayı silemiyorum")]
    [InlineData("gider ekle")]
    public void Hazir_soru_kayit_sorusu_sayilmaz(string text)
        => AssistantRecordQuestion.Parse(text).ShouldBeNull();

    /// <summary>
    /// Konuşulan bir kayıt varken de hazır sorular kendi cevabını bulmalı. Türü yazılan cümle ("proje bütçesi") hariç:
    /// o, konuşulan kayıt aynı türdense onu sorar.
    /// </summary>
    [Fact]
    public void Hazir_cumleler_takip_sorusuna_kaymaz()
    {
        var taken = AssistantSentences.Clean.Concat(AssistantSentences.Misspelled)
            .Where(s => AssistantRecordQuestion.Parse(s.Text)is { IsFollowUp: true, Kind: null })
            .Select(s => s.Key + ": " + s.Text);

        taken.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("kapadokyanın bütçesi", "Kapadokya Turizm", true)]
    [InlineData("kapadokya projesine görev nasıl eklerim", "Kapadokya Turizm", false)]
    [InlineData("fatura nasıl ödenir", "Kapadokya Turizm", false)]
    [InlineData("kapadokya müze durumu", "Kapadokya Turizm", false)]
    public void Butun_kelimeler_adda_gecmeli(string text, string title, bool expected)
        => (AssistantRecordQuestion.Parse(text)?.IsNamedBy(title, null) ?? false).ShouldBe(expected);

    [Fact]
    public void Gorev_kodu_numarayla_bulunur()
    {
        foreach (var text in new[] { "GRV-12 ne durumda", "grv 12 kimde", "grv12" })
        {
            AssistantRecordQuestion.Parse(text).ShouldNotBeNull().TaskNumber.ShouldBe(12);
        }
    }

    [Fact]
    public void Kayit_baglamda_ve_anahtarda_tasinir()
    {
        var record = new AssistantRecordRef(AssistantRecordRef.Project, Guid.NewGuid());

        AssistantRecordRef.OfContext("Project," + record.ToContext()).ShouldBe(record);
        AssistantRecordRef.OfKey(record.ToKey(AssistantAspect.Budget)).ShouldBe((record, AssistantAspect.Budget));
        AssistantRecordRef.OfPage("/Projects/ProjectDetails/" + record.Id).ShouldBe(record);

        AssistantRecordRef.OfContext("Project,@user:" + record.Id.ToString("N") + ",@project:x").ShouldBeNull();
        AssistantRecordRef.OfKey("Rec:project:" + record.Id.ToString("N") + ":99").ShouldBeNull();
        AssistantRecordRef.OfKey("TaskCreate").ShouldBeNull();
    }
}
