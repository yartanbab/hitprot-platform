using System;
using Apya.Platform.Grants;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>Hibe dosyasının ortak başlığının (<c>_GrantFileHeader</c>) girdisi: hangi dosya, hangi bölüm.</summary>
public record GrantFileHeaderViewModel(Guid? ApplicationId, Guid? InterestId, GrantFileSection Section)
{
    /// <summary>
    /// Bölümün adresi. Kendi sayfası olan bölüm o sayfada kalır; olmayanlar ve başvuru kaydı
    /// doğmamış dosyanın bütün bölümleri <c>/Grants/File</c>'da açılır.
    /// </summary>
    /// <param name="canOpenHostDetail">Danışman özeti yalnız düzenleme izni olan danışmana açıktır.</param>
    public static string UrlOf(GrantFileSection section, Guid? applicationId, Guid? interestId, bool canOpenHostDetail)
    {
        if (applicationId == null) { return $"/Grants/File?interestId={interestId}&section={section}"; }

        return section switch
        {
            GrantFileSection.Ozet when canOpenHostDetail => $"/Grants/DetailHost?id={applicationId}",
            GrantFileSection.Karar => $"/Grants/Appeal?id={applicationId}",
            GrantFileSection.Belgeler => $"/Grants/Documents?id={applicationId}",
            GrantFileSection.Raporlar => $"/Grants/Implementation?id={applicationId}",
            _ => $"/Grants/File?id={applicationId}&section={section}"
        };
    }
}
