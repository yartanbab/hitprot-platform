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
    Comment, Subtask, Board, Team, Rate, Delivery, Report, Appeal, Decision, Consultant, Idea, Address, Logo,
    User, Role, Password, Account, Session, Appearance, Menu, Shortcut, QuickAction, Help, ReleaseNote, Feedback,
    Privacy, Form, Ai,
    Interest, Add, Assign, See, Upload, Change, Upgrade, Delete, Fill, Print, Meaning,
    Close, Export, Import, Share, Copy, Move, Undo, Search, Send, Pay, Follow, Dismiss, Forget, Sync, Read,
    New, Overdue, Week, Mine, Count, Risk, Missing, Deadline, Status, Suitable, Finish, Reply, Push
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
        (AssistantConcept.Calendar, T, "takvim ajanda etkinlik"),
        (AssistantConcept.Document, T, "belge dosya evrak dokuman"),
        (AssistantConcept.Notification, T, "bildirim uyari"),
        (AssistantConcept.Package, T, "paket abonelik uyelik"),
        (AssistantConcept.Company, T, "kurum sirket firma"),
        (AssistantConcept.Score, T, "uyum puan skor"),
        (AssistantConcept.Comment, T, "yorum"),
        (AssistantConcept.Subtask, T, "altgorev"),
        (AssistantConcept.Board, T, "pano kartpano kanban"),
        (AssistantConcept.Team, T, "=ekip =ekibi =ekibe =ekibin =ekibini =ekibimi =ekipten =takim =takima =uye =uyeyi =uyesi =uyesini =uyeler"),
        (AssistantConcept.Rate, T, "doviz =kur =kuru =kurlar =kurlari =kurunu"),
        (AssistantConcept.Delivery, T, "teslim"),
        (AssistantConcept.Report, T, "rapor"),
        (AssistantConcept.Appeal, T, "itiraz"),
        (AssistantConcept.Decision, T, "karar"),
        (AssistantConcept.Consultant, T, "danisman mesaj"),
        (AssistantConcept.Idea, T, "fikir fikri"),
        (AssistantConcept.Address, T, "adres unvan"),
        (AssistantConcept.Logo, T, "=logo =logosu =logoyu =logomuz =logomuzu"),
        (AssistantConcept.User, T, "kullanici"),
        (AssistantConcept.Role, T, "=rol =role =rolu =rolunu =roller yetki"),
        (AssistantConcept.Password, T, "sifre parola"),
        (AssistantConcept.Account, T, "profil =hesabim =hesabimi eposta =mail =mailimi =email"),
        (AssistantConcept.Session, T, "=cikis cikisyap oturum"),
        (AssistantConcept.Appearance, T, "=dil =dili =dilini ingilizce turkce =tema =temayi =temasi karanlik koyu"),
        (AssistantConcept.Menu, T, "=menu =menuyu =menude =menuden =menusu =menuler"),
        (AssistantConcept.Shortcut, T, "kisayol klavye"),
        (AssistantConcept.QuickAction, T, "hizliislem"),
        (AssistantConcept.Help, T, "=yardim tanitim"),
        (AssistantConcept.ReleaseNote, T, "yenilik surumnot"),
        (AssistantConcept.Feedback, T, "geribildirim sikayet hatabildir sorunbildir"),
        (AssistantConcept.Privacy, T, "kvkk gizlilik aydinlatma kisisel"),
        (AssistantConcept.Form, T, "=form formu =formda formlar anket"),
        (AssistantConcept.Ai, T, "yapayzeka =ai"),
        (AssistantConcept.Interest, A, "ilgi ilgilen"),
        (AssistantConcept.Add, A, "ekle olustur =ac acar acma acil aciyo =gir girer giril giriyo girmek kaydet =kaydi hazirla =yaz =yazarim =yazmak =yazabilirim davet"),
        (AssistantConcept.New, D, "yeni"),
        (AssistantConcept.Assign, A, "=ata atar atama atiyo sorumlu devret =ver =vermek =veririm"),
        (AssistantConcept.See, A, "=gor gorur gorun goru gormek nerede nerde nereden nerden =bul bulur bulab goster =bak bakar"),
        (AssistantConcept.Upload, A, "yukle"),
        (AssistantConcept.Change, A, "degistir ayarla tercih duzenle guncelle"),
        (AssistantConcept.Upgrade, A, "yukselt buyut yenile"),
        (AssistantConcept.Delete, A, "=sil siler silini silinen silinme =silinsin silme kaldir iptal gericek vazgec =cikar =cikarmak cikart"),
        (AssistantConcept.Fill, A, "doldur tamamla"),
        (AssistantConcept.Print, A, "yazdir indir =pdf =ciktisi =ciktisini"),
        (AssistantConcept.Close, A, "kapat gizle arsiv"),
        (AssistantConcept.Export, A, "excel =csv =xlsx =disa disaaktar disariaktar"),
        (AssistantConcept.Import, A, "=ice iceaktar iceriaktar"),
        (AssistantConcept.Share, A, "paylas yayinla baglanti link"),
        (AssistantConcept.Copy, A, "kopyala cogalt"),
        (AssistantConcept.Move, A, "=tasi tasimak =tasirim =tasinir tasima"),
        (AssistantConcept.Undo, A, "=geri gerial gerigetir geriyukle copkutu"),
        (AssistantConcept.Search, A, "filtre =ara arama ararim"),
        (AssistantConcept.Send, A, "gonder"),
        (AssistantConcept.Pay, A, "odeme odendi =ode"),
        (AssistantConcept.Follow, A, "takip"),
        (AssistantConcept.Dismiss, A, "ilgilenmi ilgilenme"),
        (AssistantConcept.Forget, A, "unut"),
        (AssistantConcept.Sync, A, "senkron google outlook =bagla =baglarim =baglamak"),
        (AssistantConcept.Read, A, "okundu okunmus"),
        (AssistantConcept.Reply, D, "cevap yanit"),
        (AssistantConcept.Push, D, "masaustu tarayici telefona telefonuma"),
        (AssistantConcept.Overdue, D, "gecik gecmis kacir"),
        (AssistantConcept.Week, D, "hafta bugun"),
        (AssistantConcept.Mine, D, "=bana benim ustum uzerim"),
        (AssistantConcept.Count, D, "=kac kacta =sayim sayisi limit kota"),
        (AssistantConcept.Risk, D, "risk tehlike"),
        (AssistantConcept.Missing, D, "eksik"),
        (AssistantConcept.Deadline, D, "=son deadline bitis yakin"),
        (AssistantConcept.Status, D, "durum asama sonuc"),
        (AssistantConcept.Suitable, D, "uygun"),
        (AssistantConcept.Meaning, A, "demek anlam nedir"),
        (AssistantConcept.Finish, D, "bitmeli bitecek bitir")
    };

    /// <summary>Anlam taşımayan kelimeler: puanı ne artırır ne düşürür.</summary>
    private static readonly HashSet<string> FillerWords = new((
        "nasil bir bu mi mu var ve icin ile ben biz lazim istiyorum istiyom yapilir yapabilirim yaparim yapcam "
        + "nasi acaba lutfen hangi ne zaman olarak o de da daha en birine birisine neler neyim nereye kisi arkadasa "
        + "hangileri olan olur sayfa sayfasi ekran ekrani miyim bende biri seyi gerekiyor gerek olmus kadar al alirim almak kullanim kullanilir kullanirim tarih tarihi tarihini tarihleri "
        + "yarar gereken gerekli etmek etme ederim edilir toplu yanlislikla yanlis veri verisi veriler verileri bilgi bilgisi bilgiler bilgileri bilgilerini bilgilerimi verilerini verilerimi")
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

    /// <summary>Olumsuz fiil: "ilgilenmiyorum", "ilgilenmem" (katlanmış yazılışla).</summary>
    public static bool IsNegated(string word)
        => word.Contains("miyo", StringComparison.Ordinal) || word.EndsWith("mem", StringComparison.Ordinal);

    /// <summary>Hatasız yazılmış sözlük kelimesi: "fatura", "eklerim".</summary>
    public static bool IsExactRoot(string word)
        => Roots.Any(r => r.Exact ? word == r.Text : word.StartsWith(r.Text, StringComparison.Ordinal));

    public static bool IsExactFiller(string word) => FillerWords.Contains(word);

    /// <summary>Dolgu kelimenin hatalı yazılışı da dolgudur: "nasl", "istyorum".</summary>
    public static bool IsFiller(string word)
        => FillerWords.Contains(word)
           || (word.Length >= 4 && LongFillerWords.Any(f =>
               Math.Abs(f.Length - word.Length) <= 1 && f[0] == word[0] && AssistantTextDistance.Full(f, word) <= 1));
}
