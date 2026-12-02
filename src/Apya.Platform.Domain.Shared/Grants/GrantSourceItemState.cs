namespace Apya.Platform.Grants;

/// <summary>Kaynak sayfasında görülen bir duyuru bağlantısının tarayıcıdaki durumu.</summary>
public enum GrantSourceItemState
{
    /// <summary>Başlığa bakıldı: hibe/destek çağrısı değil (sonuç, personel ilanı…). Bir daha sorulmaz.</summary>
    HibeDegil = 0,

    /// <summary>Başlık hibe çağrısı gibi görünüyor; detay sayfası henüz okunmadı.</summary>
    Bekliyor = 1,

    /// <summary>Detay okundu, taslak çağrı oluşturuldu.</summary>
    TaslakOlustu = 2,

    /// <summary>Listede zaten olan bir çağrı; taslak açılmadı.</summary>
    Mukerrer = 3,

    /// <summary>Detay okunamadı ya da ad/kurum çıkarılamadı; elle bakılmalı.</summary>
    Hatali = 4
}
