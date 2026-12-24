using System;
using System.Collections.Generic;
using System.IO;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Net.Http.Headers;

namespace Apya.Platform.Web.Services;

/// <summary>Saklanan dosyayı indirme ya da tarayıcıda görüntüleme yanıtı olarak verir.</summary>
public static class StoredFileResults
{
    /// <summary>
    /// Tarayıcıda açılmasına izin verilen türler. Betik çalıştırabilen türler (html, svg, xml) buraya EKLENMEZ:
    /// kullanıcının yüklediği dosya bizim adresimizden ve oturumumuzla açılıyor.
    /// </summary>
    private static readonly Dictionary<string, string> InlineTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".txt"] = "text/plain; charset=utf-8",
        [".csv"] = "text/plain; charset=utf-8"
    };

    /// <param name="inline">
    /// Görüntüleme istendi. Tarayıcının açamadığı tür (Word, Excel, zip) yine indirilir; pencere bunu yanıtın
    /// içerik türünden anlar.
    /// </param>
    public static IActionResult StoredFile(
        this PageModel page, IUploadedFileRootFolderProvider rootFolder, GrantDocumentFileRefDto reference, bool inline)
    {
        var path = rootFolder.ResolveSafePath(reference.StoredFileName);
        if (path == null || !File.Exists(path))
        {
            return page.NotFound();
        }

        // Tür, yüklemede beyaz listeden geçen SAKLANAN uzantıdan okunur; kullanıcının verdiği addan değil.
        if (!inline || !InlineTypes.TryGetValue(Path.GetExtension(reference.StoredFileName), out var contentType))
        {
            return page.PhysicalFile(path, "application/octet-stream", reference.OriginalFileName);
        }

        var disposition = new ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName(reference.OriginalFileName);
        page.Response.Headers.ContentDisposition = disposition.ToString();
        return page.PhysicalFile(path, contentType);
    }
}
