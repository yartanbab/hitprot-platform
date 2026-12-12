namespace Apya.Platform.Calendars;

/// <summary>
/// Takvimin beslendiği kaynaklar. Her kaynak kendi iznine bağlıdır; izin yoksa
/// kaynak sorgusu HİÇ atılmaz (bkz. CalendarFeedProvider).
/// </summary>
public enum CalendarSourceType
{
    /// <summary>Son tarihi (DueDate) olan görevler.</summary>
    Task = 1,

    /// <summary>Fatura vadeleri.</summary>
    Invoice = 2,

    /// <summary>Hibe son tarihleri: başvuru çağrısı kapanışı + ara rapor (milestone).</summary>
    Grant = 3,

    /// <summary>Gider kayıtları (Expense.ExpenseDate).</summary>
    Expense = 4,

    /// <summary>Gelir kayıtları (IncomeEntry.IncomeDate).</summary>
    Income = 5,

    /// <summary>
    /// Kasa hareketleri. Takvimde gösterilmez (kullanıcı kararı 2026-12-12: kasa ekranlarda yok);
    /// değer, kayıtlı kaynak tercihleri ve React kodlarıyla eşleşme için durur.
    /// </summary>
    CashMovement = 6,

    /// <summary>
    /// Bağlı Google/Outlook hesabından okunan etkinlik. Diğerleri gibi bir Platform
    /// iznine DEĞİL, kullanıcının kendi hesap bağlantısına bağlıdır; bu yüzden iç
    /// kaynak döngüsünde yer almaz, ayrı uçtan gelir (GetExternalEventsAsync).
    /// </summary>
    ExternalEvent = 7
}

/// <summary>
/// Takvimin İÇ kaynakları — her biri bir Platform iznine bağlı ve tek feed
/// çağrısında toplanır. Dış takvim etkinliği bilerek DIŞARIDA: izin modeli ve
/// hata toleransı farklı (bkz. <see cref="CalendarSourceType.ExternalEvent"/>).
/// </summary>
public static class CalendarSources
{
    public static readonly CalendarSourceType[] Internal =
    {
        CalendarSourceType.Task,
        CalendarSourceType.Invoice,
        CalendarSourceType.Grant,
        CalendarSourceType.Expense,
        CalendarSourceType.Income
    };
}
