namespace Apya.Platform.Projects;

/// <summary>
/// Projenin yaşam döngüsü (Faz 3). Kapandı: görev ve finans YAZIMI kilitlidir, okuma/rapor serbest;
/// yeniden açmak gerekçe ister. Sayısal değerler kalıcıdır (veritabanında int).
/// </summary>
public enum ProjectStatus
{
    Planned = 0,
    Active = 1,
    OnHold = 2,
    Closed = 3
}
