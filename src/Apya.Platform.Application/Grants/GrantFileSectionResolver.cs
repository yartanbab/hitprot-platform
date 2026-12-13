using System;

namespace Apya.Platform.Grants;

/// <summary>
/// Hangi bölümde müdahale edilebilir. Kilitli bölüm YOKTUR: hepsi görünür ve okunur; etkin olmayan
/// bölüm salt okunurdur ve müdahaleyi hangi olayın açacağını söyler.
///
/// <para>🔴 Aşamaya değil, GERİ DÖNMEYEN olgulara bakar: kabul kararı sonradan düzeltilince aşama
/// geri gider ama etkinleşmiş bölüm salt okunura dönmez.</para>
/// </summary>
internal static class GrantFileSectionResolver
{
    public static GrantFileUnlockEvent UnlockEventOf(GrantFileSection section) => section switch
    {
        GrantFileSection.Ozet or GrantFileSection.FikirVeGorusme => GrantFileUnlockEvent.IlgiIletildi,
        GrantFileSection.BasvuruKaydi or GrantFileSection.Karar or GrantFileSection.Belgeler
            => GrantFileUnlockEvent.SurecAcildi,
        GrantFileSection.ProjePlani => GrantFileUnlockEvent.KabulKarari,
        GrantFileSection.Raporlar => GrantFileUnlockEvent.ProjeBasladi,
        _ => throw new ArgumentOutOfRangeException(nameof(section), section, null)
    };

    /// <summary>Sonraki olay gerçekleşmişse öncekiler de gerçekleşmiş sayılır (ör. kararı girilmemiş ama projesi olan eski dosya).</summary>
    public static bool IsEnabled(GrantFileSection section, GrantFileFacts facts) => UnlockEventOf(section) switch
    {
        GrantFileUnlockEvent.IlgiIletildi => facts.InterestStatus.HasValue || facts.HasApplication,
        GrantFileUnlockEvent.SurecAcildi => facts.HasApplication,
        GrantFileUnlockEvent.KabulKarari => facts.HasPositiveDecision || facts.HadPositiveDecision || facts.HasProject,
        GrantFileUnlockEvent.ProjeBasladi => facts.HasProject,
        var other => throw new ArgumentOutOfRangeException(nameof(section), other, null)
    };
}
