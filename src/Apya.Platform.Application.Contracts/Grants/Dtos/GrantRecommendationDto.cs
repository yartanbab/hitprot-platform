using System;
using System.Collections.Generic;

namespace Apya.Platform.Grants.Dtos;

/// <summary>13b · Takip notu girişi.</summary>
public class SetGrantBookmarkNoteInput
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Çağrı seçilmedi.")]
    public Guid GrantCallId { get; set; }

    [System.ComponentModel.DataAnnotations.StringLength(500, ErrorMessage = "Takip notu en fazla 500 karakter olabilir.")]
    public string? Note { get; set; }
}

public class DismissGrantRecommendationInput
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Çağrı seçilmedi.")]
    public Guid GrantCallId { get; set; }

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Bir gerekçe seçin.")]
    [System.ComponentModel.DataAnnotations.EnumDataType(typeof(GrantDismissReason), ErrorMessage = "Geçersiz gerekçe.")]
    public GrantDismissReason? Reason { get; set; }

    [System.ComponentModel.DataAnnotations.StringLength(GrantRecommendationEventConsts.MaxNoteLength,
        ErrorMessage = "Not en fazla 256 karakter olabilir.")]
    public string? Note { get; set; }
}

/// <summary>Tenant çağrı feed öğesi — canlı hesaplanır (kalıcı değil).</summary>
public class GrantRecommendationDto
{
    public Guid GrantCallId { get; set; }
    public Guid GrantId { get; set; }
    public string GrantName { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Period { get; set; } = string.Empty;
    public DateTime? Deadline { get; set; }
    public int? DaysRemaining { get; set; }
    public decimal? MaxAmount { get; set; }
    /// <summary>Tutarların para birimi (TRY/EUR/USD/GBP).</summary>
    public string Currency { get; set; } = "TRY";
    public int Score { get; set; }

    /// <summary>Skorun boyut kırılımı — kartın "Neden?" penceresi; detaydaki panelle aynı hesap.</summary>
    public List<GrantScoreDimensionDto> ScoreDimensions { get; set; } = new();

    /// <summary>Programın şart koyduğu ama kurumun verisi olmadığı için ölçülemeyen boyutlar.</summary>
    public List<GrantMatchDimension> MissingFirmData { get; set; } = new();
    public bool AlreadyApplied { get; set; }

    /// <summary>
    /// Kiracının bu çağrıya bıraktığı SON ilgi talebinin durumu; hiç talep yoksa null.
    /// Kart CTA'sı buna bakar: talep sürüyorsa buton yerine rozet çıkar.
    /// </summary>
    public GrantInterestStatus? InterestStatus { get; set; }

    /// <summary>Host bu çağrıyı bu firmaya bilinçli olarak gönderdi mi (B3 host-push).</summary>
    public bool IsHostRecommended { get; set; }

    /// <summary>H-07 · Danışmanın öneriyle gönderdiği not (kartta firmaya gösterilir); yoksa null.</summary>
    public string? HostRecommendationNote { get; set; }

    /// <summary>Program kurumun "başvurmak istediği programlar" arasında: kartta rozet, aynı kovada üst sıra.</summary>
    public bool IsDesiredProgram { get; set; }

    /// <summary>Çağrı son 7 gün içinde yayına girdi: kartta "Yeni" rozeti (<c>GrantCall.IsNewOn</c>).</summary>
    public bool IsNew { get; set; }

    /// <summary>Kurumun ilgilendiği benzer program (skora +10); yoksa null.</summary>
    public string? SimilarLikedProgram { get; set; }

    /// <summary>Kurumun "alan dışı" dediği benzer program (skor ¼ düştü); yoksa null.</summary>
    public string? SimilarOutOfScopeProgram { get; set; }

    /// <summary>Kurumun istemediğim dediği konu ya da destek türü: skor yarıya inmiştir, kart nedenini söyler.</summary>
    public GrantPreferenceExclusion PreferenceExclusion { get; set; }

    // --- 13b · Takip ettiklerim ---

    /// <summary>Firmanın takip notu; yalnız takipteki çağrıda ve not yazıldıysa dolu.</summary>
    public string? BookmarkNote { get; set; }

    /// <summary>Takibe alınma zamanı; takipte değilse null.</summary>
    public DateTime? BookmarkedAt { get; set; }

    /// <summary>Danışman firma adına işaretlediyse adı; firma kendi işaretlediyse null.</summary>
    public string? BookmarkedByName { get; set; }

    /// <summary>Firma "İlgilenmiyorum" dedi ve geri almadı. "Size Önerilen"de yer almaz.</summary>
    public bool IsDismissed { get; set; }

    /// <summary>Kapatma gerekçesi; kapalı değilse null.</summary>
    public GrantDismissReason? DismissReason { get; set; }

    /// <summary>Kapatma zamanı; kapalı değilse null.</summary>
    public DateTime? DismissedAt { get; set; }

    /// <summary>12b · Programın afişi (saklanan ad); yoksa kart kuruma özel zemin çizer.</summary>
    public string? PosterFileName { get; set; }

    /// <summary>Çağrı firmaya önerilir mi: skor >= program eşiği ya da host-push.
    /// False olanlar da kiracıya listelenir ("Diğer Açık Çağrılar"), yalnız ayrı blokta.</summary>
    public bool IsRecommended { get; set; }

    // --- 1d/9a · kiracı yüzeyi ---
    /// <summary>Destek oranı — kartlardaki tutar/oran kutusu.</summary>
    public int? SupportRatePercent { get; set; }

    // --- Gelişmiş filtre (kiracı Fırsatlar ekranı; süzme tarayıcıda yapılır) ---
    /// <summary>Asgari destek tutarı (<see cref="Currency"/> cinsinden); yoksa null.</summary>
    public decimal? MinAmount { get; set; }
    public GrantRepaymentType RepaymentType { get; set; }
    public bool RequiresConsortium { get; set; }
    public bool PrefersFemaleEntrepreneur { get; set; }
    public bool PrefersYoungEntrepreneur { get; set; }
    /// <summary>Sektör etiketleri; boşsa programda sektör kısıtı yok.</summary>
    public List<string> Sectors { get; set; } = new();
    /// <summary>Bölge etiketleri; boşsa program ülke geneline açık.</summary>
    public List<string> Regions { get; set; } = new();
    /// <summary>Anahtar kelime etiketleri — serbest metin araması bunlarda da arar.</summary>
    public List<string> Keywords { get; set; } = new();

    /// <summary>Kiracının bu çağrıya göre durduğu kova (Uygun / Koşullu / Uygun değil).</summary>
    public GrantEligibilityBucket Bucket { get; set; }

    /// <summary>Kartlardaki "neden uygun" maddeleri — kanıtlı sağlanan şartlar.</summary>
    public List<GrantEligibilityRule> PassedRules { get; set; } = new();

    /// <summary>Açıkça sağlanmayan şartlar.</summary>
    public List<GrantEligibilityRule> FailedRules { get; set; } = new();

    /// <summary>Firma verisi eksik olduğu için ölçülemeyen şartlar.</summary>
    public List<GrantEligibilityRule> UnknownRules { get; set; } = new();

    /// <summary>Kurumu eleyen parametre şartının adı (ör. "Eş finansman kapasitesi (TL)"); yoksa null.</summary>
    public string? FailedParameter { get; set; }

    /// <summary>Değeri girilmediği ya da süresi dolduğu için ölçülemeyen parametre şartının adı; yoksa null.</summary>
    public string? UnknownParameter { get; set; }

    /// <summary>"Neden?" penceresi: kurumu eleyen parametre şartlarının adları.</summary>
    public List<string> FailedParameters { get; set; } = new();

    /// <summary>"Neden?" penceresi: ölçülemeyen parametre şartlarının adları.</summary>
    public List<string> UnknownParameters { get; set; } = new();

    /// <summary>Tek satırlık gerekçenin dayandığı şart. Uygun çağrılarda null.</summary>
    public GrantEligibilityRule? ReasonRule { get; set; }

    /// <summary>Gerekçedeki firma değeri ("7 yıl").</summary>
    public string? ReasonFirmValue { get; set; }

    /// <summary>Gerekçedeki program eşiği ("2").</summary>
    public string? ReasonGrantValue { get; set; }

    /// <summary>Engel firmanın kendi elinde mi — "sadece giderilebilir eksikler" süzgeci.</summary>
    public bool IsFixable { get; set; }

    /// <summary>Başvuru zorluğu (1-5).</summary>
    public int Difficulty { get; set; }

    public bool IsBookmarked { get; set; }
}
