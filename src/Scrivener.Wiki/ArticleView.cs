using System.Globalization;
using System.Text.RegularExpressions;
using Scrivener.Core.Project;
using Scrivener.Core.Rtf;
using Scrivener.Core.Text;

namespace Scrivener.Wiki;

/// <summary>Artykuły powiązane z dokumentami projektu: cele, do których mogą prowadzić linki wewnętrzne Scrivenera.</summary>
public sealed class LinkedArticles
{
    // W RTF obraz zajmuje dwa razy tyle co plik, a każda zmiana dokumentu tworzy kopię.
    private const long MaxImageBytes = 10 * 1024 * 1024;

    private readonly ScrivenerProject project;
    private readonly IWikiStore store;
    private readonly Lazy<IReadOnlyList<string>> articles;
    private readonly Lazy<IReadOnlyList<string>> images;
    private readonly Dictionary<string, bool> readable = [];
    private readonly Dictionary<string, string> documents = new(StringComparer.OrdinalIgnoreCase);

    public LinkedArticles(ScrivenerProject project, IWikiStore store)
    {
        this.project = project;
        this.store = store;
        articles = new(store.List);
        images = new(store.Images);
        foreach (var item in project.Items())
        {
            if (project.Definitions.WikiPath(item) is { } path)
            {
                documents.TryAdd(path, item.Id);
            }
        }
    }

    public ArticleView View(string path, string body) => new(this, path, body);

    /// <summary>UUID dokumentu, do którego prowadzi link; <c>null</c>, gdy artykułu nie ma w projekcie.</summary>
    internal string? Document(WikiLink link, string from) =>
        documents.Count > 0 && store.Dialect.Resolve(link, from, articles.Value) is { } path ? documents.GetValueOrDefault(path) : null;

    /// <summary>Ścieżka obrazu, który można osadzić; <c>null</c>, gdy go nie ma, jest za duży albo uszkodzony.</summary>
    internal string? ImagePath(WikiLink image, string from)
    {
        if (store.Dialect.ResolveImage(image, from, images.Value) is not { } path)
        {
            return null;
        }

        if (!readable.TryGetValue(path, out var isReadable))
        {
            readable[path] = isReadable = Image(path) is not null;
        }

        return isReadable ? path : null;
    }

    internal RtfImage? Image(string path) => store.ReadImage(path, MaxImageBytes) is { } content ? RtfImage.Read(content) : null;

    internal string? Path(string documentId) => documents.FirstOrDefault(d => string.Equals(d.Value, documentId, StringComparison.OrdinalIgnoreCase)).Key;

    internal IReadOnlyList<string> Paths => articles.Value;

    internal IWikiDialect Dialect => store.Dialect;

    internal StyleSheet Styles => project.Styles;
}

/// <summary>
/// Artykuł w postaci wygodnej do czytania w Scrivenerze: linki wewnętrzne zamiast składni wiki, tytuły calloutów, ☐ i ☑
/// oraz pogrubione nagłówki, na które projekt nie ma stylu. Składnia, której dokument nie pokazuje, wraca z pliku artykułu.
/// </summary>
public sealed partial class ArticleView(LinkedArticles linked, string path, string body) : IMarkdownView
{
    private sealed record Shown(string Source, string Text, string DocumentId);

    public string Show(string markdown)
    {
        // Linki najpierw, bo kod i komentarze trzeba rozpoznać w całym tekście. Wiersze zostają na swoich miejscach.
        var original = markdown.Split('\n');
        var lines = linked.Dialect.ReplaceLinks(markdown, (link, source) => ShownLink(link, source)?.Text).Split('\n');
        lines = linked.Dialect.ReplaceImages(string.Join('\n', lines), (image, _) => ShownImage(image)).Split('\n');
        string? fence = null;
        var table = 0; // Pierwszy wiersz za bieżącą tabelą.
        for (var i = 0; i < lines.Length; i++)
        {
            if (fence is not null)
            {
                lines[i] = original[i];
                fence = lines[i].Trim() == fence ? null : fence;
            }
            else if ((fence = MarkdownMerge.FenceOf(lines[i])) is null)
            {
                table = Math.Max(table, i + MarkdownMerge.TableLength(original, i));
                // HTML i niepoprawną tabelę dokument pokazuje dosłownie, więc link wewnętrzny byłby tam tylko długim adresem.
                lines[i] = i < table ? lines[i] : original[i].TrimStart() is ['|' or '<', ..] ? original[i] : ShowLine(lines[i]);
            }
        }

        return string.Join('\n', lines);
    }

    /// <summary>Obraz dla klucza z <see cref="Show"/>.</summary>
    public RtfImage? Image(string key)
    {
        var parts = key.Split('?');
        return linked.Image(Uri.UnescapeDataString(parts[0])) is { } image
            ? image with { DisplayWidth = parts.Length > 1 && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var width) ? width : 0 }
            : null;
    }

    /// <summary>Liczba obrazów osadzonych w artykule, także takich, których plik zniknął.</summary>
    public int CountImages(string markdown) => Images(markdown).Count;

    /// <summary>
    /// Obrazy, które autor przeniósł do innego akapitu, dostają zapis z artykułu. Obraz wstawiony w Scrivenerze zostaje jako
    /// <see cref="RtfDocument.ImageText"/>, bo serwer nie zapisuje plików graficznych.
    /// </summary>
    public string RestoreMovedImages(string markdown)
    {
        var missing = Images(body);
        foreach (var present in Images(markdown))
        {
            missing.Remove(present);
        }

        return RestoreImages(markdown, missing);
    }

    public string Restore(string shown, string? original)
    {
        var text = RestoreImages(RestoreLinks(shown, original), original is null ? [] : Images(original));
        text = ShownTask().Replace(text, m => $"{m.Groups["marker"].Value}[{(m.Groups["box"].Value == "☐" ? " " : "x")}]");
        if (original is null)
        {
            return text;
        }

        if (Callout().Match(original) is { Success: true } callout && text.StartsWith("> ", StringComparison.Ordinal) && Unbold(text[2..]) is { } title)
        {
            var isDefault = callout.Groups["title"].Value.Trim().Length == 0 && title == DefaultTitle(callout);
            return $"> {callout.Groups["mark"].Value}{(isDefault ? "" : " " + title)}";
        }

        return Heading().Match(original) is { Success: true } heading && !HasStyle(heading) && Unbold(text) is { } name
            ? $"{heading.Groups["marks"].Value} {name}"
            : text;
    }

    private List<string> Images(string markdown)
    {
        var result = new List<string>();
        linked.Dialect.ReplaceImages(markdown, (_, source) =>
        {
            result.Add(source);
            return null;
        });
        return result;
    }

    private static string RestoreImages(string text, List<string> sources)
    {
        var next = 0;
        return ImageToken().Replace(text, match => next < sources.Count ? sources[next++] : match.Value);
    }

    private string? ShownImage(WikiLink image)
    {
        if (linked.ImagePath(image, path) is not { } file)
        {
            return null;
        }

        // Rozmiar w pikselach, np. ![[mapa.png|300]] albo ![opis|300x200](mapa.png).
        var size = ImageSize().Match(image.Text) is { Success: true } match ? "?" + match.Groups["width"].Value : "";
        return $"![](scrivimg://{Uri.EscapeDataString(file)}{size})";
    }

    private string ShowLine(string line)
    {
        if (Callout().Match(line) is { Success: true } callout)
        {
            var title = callout.Groups["title"].Value.Trim();
            return $"> {Bold(title.Length > 0 ? title : DefaultTitle(callout))}";
        }

        if (Heading().Match(line) is { Success: true } heading && !HasStyle(heading))
        {
            return $"{heading.Groups["indent"].Value}{Bold(heading.Groups["text"].Value)}";
        }

        return Task().Replace(line, m => $"{m.Groups["marker"].Value}{(m.Groups["box"].Value == " " ? "☐" : "☑")}");
    }

    /// <summary>Kursywa na brzegu zlałaby się ze znakami pogrubienia, więc wtedy znika.</summary>
    private static string Bold(string text)
    {
        var plain = text.Replace("**", "", StringComparison.Ordinal).Trim();
        return $"**{(plain is ['*', ..] or [.., '*'] ? plain.Replace("*", "", StringComparison.Ordinal) : plain)}**";
    }

    private bool HasStyle(Match heading) => linked.Styles.Heading(heading.Groups["marks"].Length) is not null;

    /// <summary>Tytuł, jaki narzędzia wiki pokazują, gdy autor go nie wpisał: nazwa rodzaju wielką literą.</summary>
    private static string DefaultTitle(Match callout)
    {
        var kind = callout.Groups["kind"].Value.Trim();
        return char.ToUpperInvariant(kind[0]) + kind[1..];
    }

    private Shown? ShownLink(WikiLink link, string source)
    {
        // Sama nazwa artykułu, bez folderu, jest czytelniejsza niż cel linku.
        var text = link.Text == link.Target ? Escape(NameOf(link.Target)) : link.Text;
        return text.Trim().Length > 0 && linked.Document(link, path) is { } id ? new Shown(source, $"[{text}](scrivlnk://{id})", id) : null;
    }

    private List<Shown> Links(string? markdown)
    {
        var result = new List<Shown>();
        if (markdown is not null)
        {
            linked.Dialect.ReplaceLinks(markdown, (link, source) =>
            {
                if (ShownLink(link, source) is { } shown)
                {
                    result.Add(shown);
                }

                return null;
            });
        }

        return result;
    }

    /// <summary>
    /// Zamienia linki wewnętrzne na składnię wiki. Najpierw szuka zapisu tego samego linku w dawnym akapicie, potem w całym
    /// artykule, a dopiero dla nowego linku tworzy własny. Link do dokumentu spoza wiki zostaje bez zmian.
    /// </summary>
    private string RestoreLinks(string text, string? original)
    {
        if (!text.Contains("(scrivlnk://", StringComparison.Ordinal))
        {
            return text;
        }

        var near = Links(original);
        var all = Links(body);
        // W komórce tabeli znak | rozdzielający cel i tekst linku wymaga ukośnika.
        var isRow = text.StartsWith('|');
        return InternalLink().Replace(text, match => isRow ? Pipe().Replace(Source(match), @"\|") : Source(match));

        string Source(Match match)
        {
            var (label, id) = (match.Groups["text"].Value, match.Groups["id"].Value);
            if (Find(near, true) is { } used)
            {
                near.Remove(used);
                return Wrapped(used);
            }

            if (Find(all, true) is { } known)
            {
                return Wrapped(known);
            }

            // Autor zmienił tekst linku: cel z kotwicą zostaje.
            if (Find(near, false) is { } relabeled)
            {
                near.Remove(relabeled);
                return linked.Dialect.WithText(relabeled.Source, Plain(label));
            }

            return linked.Path(id) is { } target ? linked.Dialect.Write(target, Plain(label), path, linked.Paths) : match.Value;

            Shown? Find(List<Shown> links, bool sameText) => links.Find(l =>
                string.Equals(l.DocumentId, id, StringComparison.OrdinalIgnoreCase) && (!sameText || Plain(TextOf(l)) == Plain(label)));

            string Wrapped(Shown link)
            {
                var marks = TextOf(link) == label ? "" : label[..label.TakeWhile(c => c == '*').Count()];
                return marks + link.Source + marks;
            }
        }
    }

    private static string TextOf(Shown link) => link.Text[1..link.Text.LastIndexOf("](", StringComparison.Ordinal)];

    /// <summary>Tekst bez pogrubienia i kursywy.</summary>
    private static string Plain(string text) => Marks().Replace(text, m => m.Groups["escaped"].Value);

    private static string Escape(string text) => Special().Replace(text, @"\$0");

    private static string NameOf(string target)
    {
        var name = target[(target.LastIndexOf('/') + 1)..];
        return name.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ? name[..^3] : name;
    }

    /// <summary>Tekst bez znaków pogrubienia; <c>null</c>, gdy pogrubiona jest tylko część.</summary>
    private static string? Unbold(string text)
    {
        // Kursywa w pogrubieniu ma te same znaki, więc na czas podziału zastępuje ją znak, którego nie ma w tekście.
        const char italic = '\u0001';
        var parts = BoldItalic().Replace(BoldLink().Replace(text, "**[${text}](${url})**"), $"**{italic}${{text}}{italic}**").Split("**");
        return parts.Length >= 3 && parts.Length % 2 == 1 && !parts.Where((_, i) => i % 2 == 0).Any(p => p.Trim().Length > 0)
            ? string.Concat(parts).Trim().Replace(italic, '*')
            : null;
    }

    [GeneratedRegex(@"^\s*>\s*(?<mark>\[!(?<kind>[^\[\]\s][^\[\]]*)\][+-]?)(?:\s+(?<title>.*))?$")]
    private static partial Regex Callout();

    [GeneratedRegex(@"^(?<indent>\s*)(?<marks>#{1,6})[ \t]+(?<text>.+?)(?:[ \t]+#+)?\s*$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^(?<marker>\s*(?:[-*+]|\d{1,9}[.)])[ \t]+)\[(?<box>[ xX])\](?=\s)")]
    private static partial Regex Task();

    [GeneratedRegex(@"^(?<marker>\s*(?:[-*+]|\d{1,9}[.)])[ \t]+)(?<box>[☐☑])(?=\s)")]
    private static partial Regex ShownTask();

    [GeneratedRegex(@"\[(?<text>[^\[\]]+)\]\(scrivlnk://(?<id>[^\s()]+)\)")]
    private static partial Regex InternalLink();

    [GeneratedRegex(@"\[\*\*(?<text>[^\[\]*]+)\*\*\]\((?<url>[^\s()]+)\)")]
    private static partial Regex BoldLink();

    [GeneratedRegex(@"\*{3}(?<text>[^*]+)\*{3}")]
    private static partial Regex BoldItalic();

    [GeneratedRegex(@"\\(?<escaped>[\\`*_{}\[\]()#+.!>|~-])|\*")]
    private static partial Regex Marks();

    [GeneratedRegex(@"!\[obraz\](?!\()")]
    private static partial Regex ImageToken();

    [GeneratedRegex(@"(?:^|\|)\s*(?<width>[1-9]\d{0,3})(?:x\d{1,4})?\s*$")]
    private static partial Regex ImageSize();

    [GeneratedRegex(@"(?<!\\)\|")]
    private static partial Regex Pipe();

    [GeneratedRegex(@"[\\`*_]")]
    private static partial Regex Special();
}
