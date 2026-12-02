using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Apya.Platform.Grants;

/// <summary>Duyuru listesindeki bir bağlantı: mutlak adres ve görünen başlık.</summary>
public sealed record GrantPageLink(string Url, string Title);

/// <summary>
/// 1a · Kaynak sayfasını yapay zekâ OLMADAN işler: duyuru bağlantılarını ayıklar, listenin
/// özetini çıkarır ve detay sayfasını düz metne çevirir. Kredinin büyük kısmı burada korunur —
/// modele yalnız yeni başlıklar ve kısaltılmış detay metni gider.
/// </summary>
public static class GrantPageParser
{
    /// <summary>Daha kısa bağlantı metinleri menü/düğme sayılır ("Devamı", "Tümü").</summary>
    public const int MinTitleLength = 12;

    public const int MaxTitleLength = 300;

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);
    private const RegexOptions Opts = RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant;

    /// <summary>
    /// Gezinme/şablon blokları: her sayfada tekrarlanır, duyuru içermez. <c>header</c> ve
    /// <c>form</c> BİLEREK yok: WordPress duyuru başlığını <c>article &gt; header</c>'a koyar,
    /// ASP.NET WebForms siteleri (birçok kamu sitesi) tüm sayfayı tek <c>form</c>'a sarar.
    /// </summary>
    private static readonly Regex BoilerplateBlocks = new(
        @"<(script|style|noscript|svg|nav|footer|iframe|template)\b[^>]*>.*?</\1\s*>", Opts, RegexTimeout);

    private static readonly Regex Comments = new(@"<!--.*?-->", Opts, RegexTimeout);

    private static readonly Regex Anchor = new(
        @"<a\b[^>]*?\bhref\s*=\s*(?:""(?<h>[^""]*)""|'(?<h>[^']*)'|(?<h>[^\s>]+))[^>]*>(?<t>.*?)</a\s*>", Opts, RegexTimeout);

    private static readonly Regex TitleAttribute = new(@"\btitle\s*=\s*(?:""(?<v>[^""]*)""|'(?<v>[^']*)')", Opts, RegexTimeout);
    private static readonly Regex BlockBreak = new(@"<(br|/p|/div|/li|/tr|/h[1-6]|/td|/th|/section|/article)\b[^>]*>", Opts, RegexTimeout);
    private static readonly Regex Tag = new(@"<[^>]+>", Opts, RegexTimeout);
    private static readonly Regex Spaces = new(@"[ \t ]+", RegexOptions.None, RegexTimeout);
    private static readonly Regex BlankLines = new(@"\n\s*\n+", RegexOptions.None, RegexTimeout);

    /// <summary>
    /// Sayfadaki duyuru bağlantıları, sayfadaki sırasıyla ve adres başına bir kez. Gezinme,
    /// başlık ve alt bilgi blokları ile kısa metinli bağlantılar atılır.
    /// </summary>
    public static IReadOnlyList<GrantPageLink> ExtractLinks(string html, Uri baseUri)
    {
        var body = Comments.Replace(html ?? string.Empty, " ");
        body = BoilerplateBlocks.Replace(body, " ");

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var links = new List<GrantPageLink>();
        foreach (Match m in Anchor.Matches(body))
        {
            var href = WebUtility.HtmlDecode(m.Groups["h"].Value).Trim();
            if (href.Length == 0
                || href.StartsWith('#')
                || href.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase)
                || href.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
                || href.StartsWith("tel:", StringComparison.OrdinalIgnoreCase)
                || !Uri.TryCreate(baseUri, href, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                continue;
            }

            var title = CleanInline(m.Groups["t"].Value);
            if (title.Length < MinTitleLength)
            {
                // Görsel kartlarda metin title özniteliğindedir.
                var attr = TitleAttribute.Match(m.Value);
                title = attr.Success ? CleanInline(attr.Groups["v"].Value) : title;
            }
            if (title.Length < MinTitleLength)
            {
                continue;
            }

            var url = new UriBuilder(uri) { Fragment = string.Empty }.Uri.AbsoluteUri;
            if (url.Length > GrantSourceItem.MaxUrlLength || !seen.Add(url))
            {
                continue;
            }

            links.Add(new GrantPageLink(url, title.Length > MaxTitleLength ? title[..MaxTitleLength] : title));
        }

        return links;
    }

    /// <summary>
    /// Bağlantı kümesinin özeti (sıradan bağımsız). Sayfadaki tarih, sayaç, oturum
    /// belirteci gibi değişen ayrıntılar özete girmez; yalnız duyurular girer.
    /// </summary>
    public static string Fingerprint(IEnumerable<GrantPageLink> links)
    {
        var lines = links
            .Select(l => l.Url + "\t" + l.Title)
            .OrderBy(s => s, StringComparer.Ordinal);
        var bytes = Encoding.UTF8.GetBytes(string.Join("\n", lines));
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    /// <summary>Detay sayfasının düz metni; satır yapısı korunur, en çok <paramref name="maxChars"/> karakter.</summary>
    public static string ToPlainText(string html, int maxChars)
    {
        var text = Comments.Replace(html ?? string.Empty, " ");
        text = BoilerplateBlocks.Replace(text, " ");
        text = BlockBreak.Replace(text, "\n");
        text = Tag.Replace(text, " ");
        text = WebUtility.HtmlDecode(text).Replace("\r", string.Empty);
        text = Spaces.Replace(text, " ");
        text = string.Join("\n", text.Split('\n').Select(l => l.Trim()));
        text = BlankLines.Replace(text, "\n\n").Trim();
        return text.Length > maxChars ? text[..maxChars] : text;
    }

    private static string CleanInline(string fragment)
    {
        var text = WebUtility.HtmlDecode(Tag.Replace(fragment, " "));
        return Spaces.Replace(text.Replace('\n', ' ').Replace('\r', ' '), " ").Trim();
    }
}
