using System.Globalization;
using System.Text.RegularExpressions;
using Scrivener.Core.Project;
using Scrivener.Core.Rtf;
using Scrivener.Core.Text;

namespace Scrivener.Wiki;

/// <summary>Articles linked to documents of the project: the targets that Scrivener's internal links can lead to.</summary>
public sealed class LinkedArticles
{
    // In RTF an image takes twice the space of its file, and every change of the document makes a backup.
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

    /// <summary>UUID of the document the link leads to; <c>null</c> when the article is not in the project.</summary>
    internal string? Document(WikiLink link, string from) =>
        documents.Count > 0 && store.Dialect.Resolve(link, from, articles.Value) is { } path ? documents.GetValueOrDefault(path) : null;

    /// <summary>Path of an image that can be embedded; <c>null</c> when it does not exist, is too large or is damaged.</summary>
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
/// An article in a form convenient to read in Scrivener: internal links instead of wiki syntax, callout titles, ☐ and ☑, and bold
/// headings for which the project has no style. Syntax that the document does not show is restored from the article file.
/// </summary>
public sealed partial class ArticleView(LinkedArticles linked, string path, string body) : IMarkdownView
{
    private sealed record Shown(string Source, string Text, string DocumentId);

    public string Show(string markdown)
    {
        // Links first, because code and comments must be recognized in the whole text. Lines stay in their places.
        var original = markdown.Split('\n');
        var lines = linked.Dialect.ReplaceLinks(markdown, (link, source) => ShownLink(link, source)?.Text).Split('\n');
        lines = linked.Dialect.ReplaceImages(string.Join('\n', lines), (image, _) => ShownImage(image)).Split('\n');
        string? fence = null;
        var table = 0; // First line after the current table.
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
                // The document shows HTML and malformed tables literally, so an internal link there would only be a long address.
                lines[i] = i < table ? lines[i] : original[i].TrimStart() is ['|' or '<', ..] ? original[i] : ShowLine(lines[i]);
            }
        }

        return string.Join('\n', lines);
    }

    /// <summary>Image for a key from <see cref="Show"/>.</summary>
    public RtfImage? Image(string key)
    {
        var parts = key.Split('?');
        return linked.Image(Uri.UnescapeDataString(parts[0])) is { } image
            ? image with { DisplayWidth = parts.Length > 1 && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var width) ? width : 0 }
            : null;
    }

    /// <summary>Number of images embedded in the article, including those whose file is gone.</summary>
    public int CountImages(string markdown) => Images(markdown).Count;

    /// <summary>
    /// Images that the author moved to another paragraph get their form from the article. An image inserted in Scrivener stays as
    /// <see cref="RtfDocument.ImageText"/>, because the server does not write image files.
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

        // Size in pixels, e.g. ![[map.png|300]] or ![caption|300x200](map.png).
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

    /// <summary>Italics at the edge would merge with the bold markers, so they are dropped then.</summary>
    private static string Bold(string text)
    {
        var plain = text.Replace("**", "", StringComparison.Ordinal).Trim();
        return $"**{(plain is ['*', ..] or [.., '*'] ? plain.Replace("*", "", StringComparison.Ordinal) : plain)}**";
    }

    private bool HasStyle(Match heading) => linked.Styles.Heading(heading.Groups["marks"].Length) is not null;

    /// <summary>Title that wiki tools show when the author did not give one: the name of the kind, capitalized.</summary>
    private static string DefaultTitle(Match callout)
    {
        var kind = callout.Groups["kind"].Value.Trim();
        return char.ToUpperInvariant(kind[0]) + kind[1..];
    }

    private Shown? ShownLink(WikiLink link, string source)
    {
        // The article name alone, without the folder, is more readable than the link target.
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
    /// Turns internal links into wiki syntax. First looks for the same link in the old paragraph, then in the whole article, and only
    /// for a new link creates its own form. A link to a document outside the wiki stays unchanged.
    /// </summary>
    private string RestoreLinks(string text, string? original)
    {
        if (!text.Contains("(scrivlnk://", StringComparison.Ordinal))
        {
            return text;
        }

        var near = Links(original);
        var all = Links(body);
        // In a table cell the | between the target and the text of a link needs a backslash.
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

            // The author changed the link text: the target with its anchor stays.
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

    /// <summary>Text without bold and italics.</summary>
    private static string Plain(string text) => Marks().Replace(text, m => m.Groups["escaped"].Value);

    private static string Escape(string text) => Special().Replace(text, @"\$0");

    private static string NameOf(string target)
    {
        var name = target[(target.LastIndexOf('/') + 1)..];
        return name.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ? name[..^3] : name;
    }

    /// <summary>Text without the bold markers; <c>null</c> when only a part is bold.</summary>
    private static string? Unbold(string text)
    {
        // Italics inside bold use the same characters, so a character absent from the text replaces them for the split.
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

    // Version 1.0.0-dev.2 and earlier wrote the Polish marker, which may still be in articles.
    [GeneratedRegex(@"!\[(?:image|obraz)\](?!\()")]
    private static partial Regex ImageToken();

    [GeneratedRegex(@"(?:^|\|)\s*(?<width>[1-9]\d{0,3})(?:x\d{1,4})?\s*$")]
    private static partial Regex ImageSize();

    [GeneratedRegex(@"(?<!\\)\|")]
    private static partial Regex Pipe();

    [GeneratedRegex(@"[\\`*_]")]
    private static partial Regex Special();
}
