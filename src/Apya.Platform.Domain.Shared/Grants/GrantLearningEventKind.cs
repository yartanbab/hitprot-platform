namespace Apya.Platform.Grants;

/// <summary>
/// Öneri modeli için tutulan kurum tepkisi (bkz. <c>GrantLearningEvent</c>). 🔴 Sayı olarak saklanır —
/// yeni tür SONA eklenir, mevcut numaralar DEĞİŞTİRİLMEZ (dışa aktarılan veri sözlüğü bu adları kullanır).
/// </summary>
public enum GrantLearningEventKind
{
    /// <summary>Kurum çağrının ayrıntısını açtı (gösterim). Aynı gün aynı çağrı için bir kez yazılır.</summary>
    DetailViewed = 1,

    /// <summary>"İlgilenmiyorum" — gerekçesiyle.</summary>
    Dismissed = 2,

    /// <summary>"Geri al": kapatılan çağrı akışa döndü.</summary>
    Restored = 3,

    /// <summary>Kurum çağrıya ilgi bildirdi.</summary>
    InterestExpressed = 4,

    /// <summary>Danışman kurum için başvuru açtı.</summary>
    ApplicationOpened = 5,

    /// <summary>Başvurunun sonucu girildi (onay / kısmi onay / red).</summary>
    DecisionRecorded = 6
}
