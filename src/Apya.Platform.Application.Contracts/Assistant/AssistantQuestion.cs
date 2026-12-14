using System.Collections.Generic;

namespace Apya.Platform.Assistant;

/// <summary>
/// Asistanın hazır sorularından biri (<see cref="AssistantCatalog"/>). Kullanıcıya görünen metinler
/// tr.json'da durur: <see cref="TitleKey"/> (soru), <see cref="AnswerKey"/> (satır satır adımlar) ve
/// <see cref="ActionKey"/> (düğme).
/// </summary>
public sealed class AssistantQuestion
{
    public const string TitlePrefix = "Assistant:Q:";
    public const string AnswerPrefix = "Assistant:A:";
    public const string ActionPrefix = "Assistant:Go:";

    /// <summary>Kalıcı anahtar (PascalCase).</summary>
    public required string Key { get; init; }

    /// <summary>Sorunun farklı söyleniş biçimleri; gösterilmez, eşleştirmede kullanılır.</summary>
    public required IReadOnlyList<string> Phrases { get; init; }

    /// <summary>Cevabın düğmesinin gittiği adres.</summary>
    public required string? Url { get; init; }

    /// <summary>Adres bir pencere mi (ABP ModalManager), sayfa mı.</summary>
    public bool IsModal { get; init; }

    /// <summary>Hedefin istediği izin; null ise oturum yeterli.</summary>
    public string? Permission { get; init; }

    /// <summary>Cevabın altında önerilen sonraki sorular (anahtar).</summary>
    public required IReadOnlyList<string> Related { get; init; }

    public string TitleKey => TitlePrefix + Key;
    public string AnswerKey => AnswerPrefix + Key;
    public string ActionKey => ActionPrefix + Key;
}
