using System;

namespace Apya.Platform.Grants;

/// <summary>
/// Programın kurumun "istemediğim" dediği bir tercihe düşmesi (Kurumsal Veriler · Başvurmak istenmeyen
/// alanlar / İstenmeyen destek türleri). Program GİZLENMEZ: uyum skoru yarıya iner ve kartta
/// "alan dışı dediniz" notu çıkar.
/// </summary>
[Flags]
public enum GrantPreferenceExclusion
{
    None = 0,

    /// <summary>Programın sektörü ya da tematik alanı istenmeyen alanlarda.</summary>
    Topic = 1,

    /// <summary>Programın destek türü ya da geri ödemeli oluşu istenmeyen destek türlerinde.</summary>
    SupportType = 2
}
