using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Apya.Platform.Search;

namespace Apya.Platform.Assistant.Dtos;

/// <summary>Cevap basamağı. Sayılar istemcide kullanılır (apya-assistant.js), değiştirilmez.</summary>
public enum AssistantOutcome
{
    /// <summary>Hazır cevap.</summary>
    Answer = 1,

    /// <summary>"Bunu mu demek istediniz?"</summary>
    Candidates = 2,

    /// <summary>Konu tanındı, istek tanınmadı: konunun soruları ve sayfası.</summary>
    Topic = 3,

    /// <summary>Tanınmadı: genel öneriler.</summary>
    Unknown = 4,

    /// <summary>Cevap var ama kullanıcının o ekrana yetkisi yok.</summary>
    Forbidden = 5,

    /// <summary>Panelin açılışı.</summary>
    Start = 6,

    /// <summary>Açıklama: "neden yapamıyorum" ya da "ne demek". İlk satır sonuç, kalanı madde madde ayrıntı.</summary>
    Explanation = 7
}

public class AskAssistantInput
{
    public const int MaxTextLength = 200;

    [Required]
    [StringLength(MaxTextLength)]
    public string Text { get; set; } = string.Empty;

    /// <summary>Bir önceki cevabın <see cref="AssistantReplyDto.Context"/> değeri: "peki nasıl silerim" konuyu buradan alır.</summary>
    [StringLength(200)]
    public string? Context { get; set; }

    /// <summary>Bulunulan sayfanın yolu (sorgusuz).</summary>
    [StringLength(200)]
    public string? Page { get; set; }
}

public class AssistantReplyDto
{
    public AssistantOutcome Outcome { get; set; }

    /// <summary>Giriş cümlesi; cevapta sorunun kendisi.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Yazım hatası düzeltilerek anlaşıldı: istemci ne anladığını belirtir.</summary>
    public bool Corrected { get; set; }

    /// <summary>Cevabın adımları; <see cref="IsLive"/> ise özet satırı ve ayrıntıları.</summary>
    public List<string> Steps { get; set; } = new();

    /// <summary>Tek bir kayda giden satırlar: <see cref="Steps"/> içindeki sıra ve adres.</summary>
    public List<AssistantLinkDto> Links { get; set; } = new();

    /// <summary>Canlı bilgi: istemci rakamın alındığı saati yazar (konuşma sekmede kalır, rakam eskir).</summary>
    public bool IsLive { get; set; }

    public AssistantActionDto? Action { get; set; }

    /// <summary>Tıklanabilir sorular: adaylar, konunun soruları ya da sonraki adımlar.</summary>
    public List<AssistantOptionDto> Options { get; set; } = new();

    /// <summary>"Aradığım bu değil" denince gösterilecek öteki adaylar.</summary>
    public List<AssistantOptionDto> Alternatives { get; set; } = new();

    /// <summary>Soruda adı geçen kayıtlar (Ctrl K aramasının sonucu).</summary>
    public List<RecordSearchResultDto> Records { get; set; } = new();

    /// <summary>Takip sorusuna taşınacak konular.</summary>
    public string? Context { get; set; }
}

public class AssistantOptionDto
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
}

public class AssistantLinkDto
{
    public int Step { get; set; }
    public string Url { get; set; } = string.Empty;
    public bool IsModal { get; set; }
}

public class AssistantActionDto
{
    public string Label { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public bool IsModal { get; set; }
}
