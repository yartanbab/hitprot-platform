using System;
using System.Security.Cryptography;
using System.Text;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// 1a · Kaynak sayfasında GÖRÜLMÜŞ bir duyuru bağlantısı. Yapay zekâ kredisini korumanın
/// temelidir: bir kez bakılan bağlantı (hibe olsun olmasın) bir daha modele gönderilmez.
/// Host kataloğudur (TenantId null).
/// </summary>
public class GrantSourceItem : AuditedAggregateRoot<Guid>, IMultiTenant
{
    public const int MaxUrlLength = 1024;
    public const int MaxTitleLength = 512;
    public const int MaxNoteLength = 256;

    /// <summary>Bekleyen bir detay bu kadar denemede okunamazsa <see cref="GrantSourceItemState.Hatali"/> olur.</summary>
    public const int MaxAttempts = 3;

    public Guid? TenantId { get; set; }
    public Guid SourceId { get; private set; }

    /// <summary>Adresin SHA-256'sı (hex) — benzersiz indeks için; adres 900 bayt indeks sınırını aşabilir.</summary>
    public string UrlHash { get; private set; } = null!;

    public string Url { get; private set; } = null!;
    public string Title { get; private set; } = null!;

    public GrantSourceItemState State { get; private set; }

    /// <summary>Modelin gerekçesi ya da hata metni.</summary>
    public string? Note { get; private set; }

    public int Attempts { get; private set; }

    /// <summary>Oluşturulan ya da eşleşen çağrı.</summary>
    public Guid? GrantCallId { get; private set; }

    protected GrantSourceItem() { }

    public GrantSourceItem(Guid id, Guid sourceId, string url, string title, GrantSourceItemState state, string? note)
        : base(id)
    {
        SourceId = sourceId;
        Url = Check.NotNullOrWhiteSpace(url, nameof(url), maxLength: MaxUrlLength).Trim();
        UrlHash = HashUrl(Url);
        Title = Clip(Check.NotNullOrWhiteSpace(title, nameof(title)).Trim(), MaxTitleLength)!;
        State = state;
        Note = Clip(note, MaxNoteLength);
    }

    public void MarkDraftCreated(Guid grantCallId)
    {
        State = GrantSourceItemState.TaslakOlustu;
        GrantCallId = grantCallId;
        Note = null;
    }

    /// <summary>Taslak oluştu ama otomatik yayına alınmadı: neden notta durur.</summary>
    public void NoteDraft(string note) => Note = Clip(note, MaxNoteLength);

    public void MarkDuplicate(Guid? grantCallId, string note)
    {
        State = GrantSourceItemState.Mukerrer;
        GrantCallId = grantCallId;
        Note = Clip(note, MaxNoteLength);
    }

    public void MarkNotGrant(string? note)
    {
        State = GrantSourceItemState.HibeDegil;
        Note = Clip(note, MaxNoteLength);
    }

    public void MarkFailed(string note)
    {
        State = GrantSourceItemState.Hatali;
        Note = Clip(note, MaxNoteLength);
    }

    /// <summary>Geçici hata (sayfa açılmadı): deneme sayısı dolana kadar bekler, sonra hatalı olur.</summary>
    public void RecordFailedAttempt(string note)
    {
        Attempts++;
        Note = Clip(note, MaxNoteLength);
        if (Attempts >= MaxAttempts)
        {
            State = GrantSourceItemState.Hatali;
        }
    }

    public static string HashUrl(string url)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url.Trim()))).ToLowerInvariant();

    private static string? Clip(string? s, int max) => s is { Length: > 0 } && s.Length > max ? s[..max] : s;
}
