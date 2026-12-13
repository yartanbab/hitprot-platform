using System;
using System.Collections.Generic;
using System.Linq;
using Apya.Platform.Grants;

namespace Apya.Platform.Assistant;

/// <summary>Kavramın cümledeki görevi.</summary>
public enum AssistantConceptKind
{
    /// <summary>Konu: fatura, görev, hibe…</summary>
    Topic,

    /// <summary>Eylem: ekle, sil, yükle…</summary>
    Action,

    /// <summary>Durum ya da niteleme: geciken, bu hafta, kaç…</summary>
    Detail
}

/// <summary>Asistanın tanıdığı kavramlar. Adları istemciye takip bağlamı olarak gider.</summary>
public enum AssistantConcept
{
    Expense, Receipt, Invoice, Income, Task, Project, Budget, Grant, Application, Calendar, Document,
    Notification, Package, Company, Score,
    Interest, Add, Assign, See, Upload, Change, Upgrade, Delete, Fill, Print, Meaning,
    New, Overdue, Week, Mine, Count, Risk, Missing, Deadline, Status, Suitable, Finish
}

/// <summary>
/// Asistanın Türkçe sözlüğü: kavram → kelime kökleri. Kökler katlanmış yazılır (küçük harf, Türkçe harf yok);
/// kelimenin BAŞI karşılaştırıldığı için ekler yazılmaz ("faturalarımızı" = <c>fatura</c>).
/// <c>=</c> ile başlayan kök yalnız birebir eşleşir: "son" kısa olduğu için "sonuç"a da takılırdı.
/// <para>Bu metinler kullanıcıya gösterilmez; soruyu tanımak içindir. Gösterilen metinler tr.json'dadır.</para>
/// </summary>
public static class AssistantVocabulary
{
    public sealed record Root(AssistantConcept Concept, string Text, bool Exact);

    private const AssistantConceptKind T = AssistantConceptKind.Topic;
    private const AssistantConceptKind A = AssistantConceptKind.Action;
    private const AssistantConceptKind D = AssistantConceptKind.Detail;

    // Sıra önemli: aynı uzaklıktaki iki kökte ÖNCE yazılan kazanır.
    private static readonly (AssistantConcept Concept, AssistantConceptKind Kind, string Roots)[] Entries =
    {
        (AssistantConcept.Expense, T, "gider masraf harcama"),
        (AssistantConcept.Receipt, T, "=fis fisi fisini fisler makbuz fotograf foto"),
        (AssistantConcept.Invoice, T, "fatura"),
        (AssistantConcept.Income, T, "gelir tahsilat"),
        (AssistantConcept.Task, T, "gorev =is =isi =isim =isler =islerim isleri yapilacak"),
        (AssistantConcept.Project, T, "proje"),
        (AssistantConcept.Budget, T, "butce"),
        (AssistantConcept.Grant, T, "hibe destek cagri tesvik =fon fonlar"),
        (AssistantConcept.Application, T, "basvur"),
        (AssistantConcept.Calendar, T, "takvim ajanda"),
        (AssistantConcept.Document, T, "belge dosya evrak dokuman"),
        (AssistantConcept.Notification, T, "bildirim uyari"),
        (AssistantConcept.Package, T, "paket abonelik uyelik"),
        (AssistantConcept.Company, T, "kurum sirket firma"),
        (AssistantConcept.Score, T, "uyum puan skor"),
        (AssistantConcept.Interest, A, "ilgi ilgilen"),
        (AssistantConcept.Add, A, "ekle olustur =ac acar acma acil aciyo =gir girer giril giriyo girmek kaydet"),
        (AssistantConcept.New, D, "yeni"),
        (AssistantConcept.Assign, A, "=ata atar atama atiyo sorumlu devret"),
        (AssistantConcept.See, A, "=gor gorur gorun goru nerede nerde nereden nerden =bul bulur bulab goster =bak bakar"),
        (AssistantConcept.Upload, A, "yukle"),
        (AssistantConcept.Change, A, "degistir ayarla tercih kapat duzenle guncelle"),
        (AssistantConcept.Upgrade, A, "yukselt buyut yenile"),
        (AssistantConcept.Delete, A, "=sil siler silin silme kaldir iptal"),
        (AssistantConcept.Fill, A, "doldur tamamla"),
        (AssistantConcept.Print, A, "yazdir indir excel =pdf"),
        (AssistantConcept.Overdue, D, "gecik gecmis kacir"),
        (AssistantConcept.Week, D, "hafta bugun"),
        (AssistantConcept.Mine, D, "=bana benim ustum uzerim"),
        (AssistantConcept.Count, D, "=kac kacta sayisi"),
        (AssistantConcept.Risk, D, "risk tehlike"),
        (AssistantConcept.Missing, D, "eksik"),
        (AssistantConcept.Deadline, D, "=son deadline bitis yakin"),
        (AssistantConcept.Status, D, "durum asama sonuc"),
        (AssistantConcept.Suitable, D, "uygun"),
        (AssistantConcept.Meaning, A, "=ne demek anlam nedir"),
        (AssistantConcept.Finish, D, "bitmeli bitecek bitir")
    };

    /// <summary>Anlam taşımayan kelimeler: puanı ne artırır ne düşürür.</summary>
    private static readonly HashSet<string> FillerWords = new((
        "nasil bir bu mi mu var ve icin ile ben biz lazim istiyorum istiyom yapilir yapabilirim yaparim yapcam "
        + "nasi acaba lutfen hangi ne zaman olarak o de da daha en birine birisine neler neyim nereye kisi arkadasa "
        + "hangileri olan olur sayfa sayfasi ekran ekrani miyim bende biri seyi gerekiyor gerek olmus kadar")
        .Split(' '), StringComparer.Ordinal);

    private static readonly string[] LongFillerWords = FillerWords.Where(w => w.Length >= 4).ToArray();

    private static readonly Dictionary<AssistantConcept, AssistantConceptKind> Kinds =
        Entries.ToDictionary(e => e.Concept, e => e.Kind);

    public static IReadOnlyList<Root> Roots { get; } = Entries
        .SelectMany(e => e.Roots.Split(' ').Select(r => new Root(e.Concept, r.TrimStart('='), r[0] == '=')))
        .ToList();

    public static AssistantConceptKind KindOf(AssistantConcept concept) => Kinds[concept];

    public static bool IsTopic(AssistantConcept concept) => Kinds[concept] == AssistantConceptKind.Topic;

    /// <summary>Küçük harf + Türkçe harf katlama; hibe eşleştirmesiyle aynı kural.</summary>
    public static string Fold(string? value) => GrantTopicVocabulary.Fold(value);

    public static bool IsExactFiller(string word) => FillerWords.Contains(word);

    /// <summary>Dolgu kelimenin hatalı yazılışı da dolgudur: "nasl", "istyorum".</summary>
    public static bool IsFiller(string word)
        => FillerWords.Contains(word)
           || (word.Length >= 4 && LongFillerWords.Any(f =>
               Math.Abs(f.Length - word.Length) <= 1 && f[0] == word[0] && AssistantTextDistance.Full(f, word) <= 1));
}
