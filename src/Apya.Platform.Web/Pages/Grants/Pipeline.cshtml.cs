using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Apya.Platform.Permissions;
using Apya.Platform.Web.Pages;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>
/// 2c · Host başvuru pipeline konsolu. Kiracı bu sayfayı açamaz: izin host-only
/// ve servis ayrıca bağlam kontrolü yapar.
/// <para>🔴 GİZLİ (2026-12-13, kullanıcı kararı): menüden ve görünüm anahtarından kalktı, adresi
/// başvuru listesine yönlenir; işaretleme ve betik duruyor. Aşama sürükleyerek ilerletilmez:
/// pano geri açılırsa da sürükle-bırak yoktur.</para>
/// </summary>
[Authorize(PlatformPermissions.Grants.Edit)]
public class PipelineModel : PlatformPageModel
{
    public IActionResult OnGet()
    {
        return Redirect("/Grants/Applications");
    }
}
