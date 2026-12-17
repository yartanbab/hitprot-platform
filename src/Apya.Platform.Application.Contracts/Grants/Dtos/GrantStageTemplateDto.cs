using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace Apya.Platform.Grants.Dtos;

/// <summary>3b · Aşama şablonu ve kullanım özeti.</summary>
public class GrantStageTemplateDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsDefault { get; set; }
    public List<GrantStageTemplateStepDto> Steps { get; set; } = new();

    /// <summary>Bu şablona bağlı program sayısı — sol listedeki "N çağrıda" değeri.</summary>
    public int GrantCount { get; set; }

    /// <summary>Şablonu değiştirmenin etkileyeceği açık başvuru sayısı (sağ paneldeki uyarı).</summary>
    public int OpenApplicationCount { get; set; }

    /// <summary>Bu şablonu kullanan çağrılar — sağ panel listesi.</summary>
    public List<GrantStageTemplateCallDto> Calls { get; set; } = new();
}

public class GrantStageTemplateStepDto
{
    /// <summary>
    /// Adımın kimliği. Düzenleyici var olan adımı BU kimlikle geri gönderir; sunucu adımı ona
    /// göre eşler. Kimlik olmadan eşleşme ancak KONUMA göre yapılabilir ve ortadaki bir adımı
    /// silmek ya da adımları yeniden sıralamak, başvuruları sessizce başka adıma kaydırır
    /// (LIF-02'nin kalan yarısı). null = yeni adım.
    /// </summary>
    public Guid? Id { get; set; }

    public int Order { get; set; }

    [Required(ErrorMessage = "Aşama adı zorunludur.")]
    [StringLength(96, ErrorMessage = "Aşama adı en fazla {1} karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(128, ErrorMessage = "Açıklama en fazla {1} karakter olabilir.")]
    public string? Note { get; set; }

    public GrantPartyRole Owner { get; set; }

    [StringLength(128, ErrorMessage = "Zorunlu evrak notu en fazla {1} karakter olabilir.")]
    public string? RequiredDocumentsNote { get; set; }

    [StringLength(128, ErrorMessage = "Tamamlanma koşulu en fazla {1} karakter olabilir.")]
    public string? CompletionCondition { get; set; }

    [Range(0, 365, ErrorMessage = "Hatırlatma 0 ile 365 gün arasında olmalıdır.")]
    public int? ReminderDays { get; set; }

    /// <summary>
    /// 🔴 DOM-01: Bu adımın karşılık geldiği sabit aşama. Pano adımlarda kalır; huni,
    /// "bugün", Hibe Yolculuğum ve Başvurularım dört değerli aşamayı okuduğu için adım
    /// taşıma bu eşlemeden türetip yazar. null = eşlenmedi, taşıma aşamaya dokunmaz.
    /// </summary>
    public GrantApplicationStage? Stage { get; set; }

    /// <summary>Hibe dosyasının altı aşamasından hangisi. Doluysa <see cref="Stage"/> ondan türetilir.</summary>
    public GrantFilePhase? Phase { get; set; }

    /// <summary>İşin yapıldığı kurum sistemi; null = gerekmiyor.</summary>
    public GrantSystemPurpose? SystemPurpose { get; set; }
}

public class GrantStageTemplateCallDto
{
    public Guid GrantCallId { get; set; }
    public string Label { get; set; } = string.Empty;
    public int OpenApplicationCount { get; set; }
}

/// <summary>3b · şablon yazma modeli. Adımlar tümüyle değiştirilir (sil-yeniden ekle).</summary>
public class CreateUpdateGrantStageTemplateDto
{
    [Required(ErrorMessage = "Şablon adı zorunludur.")]
    [StringLength(96, ErrorMessage = "Şablon adı en fazla {1} karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(256, ErrorMessage = "Açıklama en fazla {1} karakter olabilir.")]
    public string? Description { get; set; }

    public bool IsDefault { get; set; }

    /// <summary>
    /// Çağıran adım kimliklerini biliyor ve gönderiyor: kimliği OLMAYAN adım yeni adımdır.
    /// Düzenleyici hep <c>true</c> gönderir. Bu işaret olmadan, var olan bütün adımlar silinip
    /// yerine yenileri eklendiğinde gelen listede hiç kimlik kalmaz ve istek, kimlik göndermeyi
    /// bilmeyen eski bir çağırandan ayırt edilemezdi (o durumda konuma göre eşleştirilir).
    /// </summary>
    public bool StepsCarryIds { get; set; }

    public List<GrantStageTemplateStepDto> Steps { get; set; } = new();
}
