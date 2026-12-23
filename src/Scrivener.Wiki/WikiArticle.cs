using System.Text;
using System.Globalization;
using System.Security.Cryptography;
using Scrivener.Core;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Scrivener.Wiki;

/// <summary>Powiązanie z dokumentem Scrivenera zapisane we front-matter pod kluczem <c>scrivener</c>.</summary>
public sealed record ScrivenerLink(string Project, string DocumentId, string? LastSync, string? SyncHash);

/// <summary>
/// Artykuł wiki: opcjonalny front-matter YAML i treść Markdown. Przechowuje oryginalny tekst, więc odczyt niczego nie normalizuje.
/// </summary>
public sealed class WikiArticle
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, throwOnInvalidBytes: true);

    private YamlMappingNode? fields;

    private WikiArticle(string path, bool hasBom, string frontMatter, string body)
    {
        Path = path;
        HasBom = hasBom;
        FrontMatter = frontMatter;
        Body = body;
    }

    /// <summary>Ścieżka względem katalogu wiki, z ukośnikami <c>/</c>.</summary>
    public string Path { get; }

    public bool HasBom { get; }

    /// <summary>Front-matter dosłownie, razem z wierszami <c>---</c>; pusty, gdy go nie ma.</summary>
    public string FrontMatter { get; }

    public string Body { get; }

    public string Text => FrontMatter + Body;

    /// <summary>Pole <c>title</c>, a gdy go nie ma, nazwa pliku.</summary>
    public string Title { get; private init; } = "";

    public string Summary { get; private init; } = "";

    /// <summary>Tagi z front-matter. Tagi w treści rozpoznaje dialekt.</summary>
    public IReadOnlyList<string> Tags { get; private init; } = [];

    public ScrivenerLink? Link { get; private init; }

    /// <summary>Dlaczego front-matter jest nieczytelny; <c>null</c>, gdy jest poprawny albo go nie ma.</summary>
    public string? FrontMatterError { get; private init; }

    public static WikiArticle Parse(string path, byte[] content)
    {
        var hasBom = content.AsSpan().StartsWith(Encoding.UTF8.Preamble);
        string text;
        try
        {
            text = StrictUtf8.GetString(content.AsSpan(hasBom ? Encoding.UTF8.Preamble.Length : 0));
        }
        catch (DecoderFallbackException e)
        {
            throw new ScrivenerException($"Artykuł {path} nie jest zapisany w UTF-8.", e);
        }

        var name = System.IO.Path.GetFileNameWithoutExtension(path);
        var (length, yaml) = Core.Text.FrontMatter.Find(text);
        YamlNode? root;
        try
        {
            root = length > 0 ? LoadYaml(yaml) : null;
        }
        catch (YamlException e)
        {
            return new WikiArticle(path, hasBom, text[..length], text[length..]) { Title = name, FrontMatterError = e.Message };
        }

        // Dwie poziome linie w treści wyglądają jak front-matter, ale nie ma między nimi pól.
        if (length == 0 || root is not (null or YamlMappingNode))
        {
            return new WikiArticle(path, hasBom, "", text) { Title = name };
        }

        var fields = root as YamlMappingNode;
        return new WikiArticle(path, hasBom, text[..length], text[length..])
        {
            fields = fields,
            Title = Scalar(fields, "title") is { Length: > 0 } title ? title : name,
            Summary = Scalar(fields, "summary") ?? "",
            Tags = ReadTags(Field(fields, "tags")),
            Link = ReadLink(Field(fields, "scrivener") as YamlMappingNode),
        };
    }

    /// <summary>Zawartość pliku. Bez zmian w artykule jest identyczna z odczytaną.</summary>
    public byte[] ToBytes() => Bytes(Text);

    /// <summary>Artykuł bez bloku <c>scrivener:</c>, z końcami linii <c>\n</c>: podstawa skrótu i porównań.</summary>
    public string Unlinked => Core.Text.FrontMatter.RemoveLink(Text).ReplaceLineEndings("\n");

    public string SyncHash => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Unlinked)));

    /// <summary>Ten sam artykuł z nowym powiązaniem. Reszta pliku zostaje bez zmian, co jest sprawdzane.</summary>
    public WikiArticle WithLink(string project, string documentId, DateTimeOffset time)
    {
        if (FrontMatterError is not null)
        {
            throw new ScrivenerException($"Front-matter artykułu {Path} jest nieczytelny, więc nie można w nim zapisać powiązania. {FrontMatterError}");
        }

        var text = Core.Text.FrontMatter.SetLink(Text, FrontMatter.Length > 0,
        [
            ("project", project), ("uuid", documentId),
            ("last_sync", $"\"{time.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)}\""), ("sync_hash", SyncHash),
        ]);
        var linked = Parse(Path, Bytes(text));
        return linked.Link?.DocumentId == documentId && linked.Unlinked == Unlinked && SameFields(linked, "scrivener")
            ? linked
            : throw new ScrivenerException($"Front-matter artykułu {Path} ma układ, w którym nie da się bezpiecznie dopisać powiązania.");
    }

    /// <summary>Artykuł z nową treścią i polami. <c>null</c> zostawia pole bez zmian; pozostałe pola nie zmieniają się nigdy, co jest sprawdzane.</summary>
    public WikiArticle With(string body, string? title, string? summary, IReadOnlyList<string>? tags)
    {
        var text = FrontMatter + body;
        var changed = new List<string>();
        Set("title", title, t => [$"title: {YamlText.Scalar(t)}"]);
        Set("summary", summary, s => s.Length == 0 ? null : [$"summary: {YamlText.Scalar(s)}"]);
        Set("tags", tags, t => t.Count == 0 ? null : ["tags:", .. t.Select(k => $"  - {YamlText.Scalar(k)}")]);
        var result = Parse(Path, Bytes(text));
        return result.FrontMatterError is null && result.Body == body && SameFields(result, [.. changed])
            && (title is null || result.Title == title) && (summary is null || result.Summary == summary)
            && (tags is null || result.Tags.SequenceEqual(tags))
            ? result
            : throw new ScrivenerException($"Front-matter artykułu {Path} ma układ, w którym nie da się bezpiecznie zmienić pól: {string.Join(", ", changed)}.");

        void Set<T>(string name, T? value, Func<T, IReadOnlyList<string>?> lines)
            where T : class
        {
            if (value is not null)
            {
                text = Core.Text.FrontMatter.SetField(text, text.Length > body.Length, name, lines(value));
                changed.Add(name);
            }
        }
    }

    private bool SameFields(WikiArticle other, params string[] except)
    {
        return Others(fields).SequenceEqual(Others(other.fields));

        IEnumerable<KeyValuePair<YamlNode, YamlNode>> Others(YamlMappingNode? node) =>
            (node?.Children ?? Enumerable.Empty<KeyValuePair<YamlNode, YamlNode>>()).Where(f => f.Key is not YamlScalarNode { Value: { } key } || !except.Contains(key));
    }

    public WikiArticle WithoutLink() => Parse(Path, Bytes(Core.Text.FrontMatter.RemoveLink(Text)));

    private byte[] Bytes(string text) => [.. HasBom ? Encoding.UTF8.Preamble : [], .. StrictUtf8.GetBytes(text)];

    private static YamlNode? LoadYaml(string yaml)
    {
        var stream = new YamlStream();
        using var reader = new StringReader(yaml);
        stream.Load(reader);
        return stream.Documents.Count == 0 ? null : stream.Documents[0].RootNode;
    }

    private static YamlNode? Field(YamlMappingNode? fields, string name) =>
        fields?.Children.FirstOrDefault(f => f.Key is YamlScalarNode { Value: { } key } && key == name).Value;

    private static string? Scalar(YamlMappingNode? fields, string name) => (Field(fields, name) as YamlScalarNode)?.Value?.Trim();

    /// <summary>Narzędzia wiki zapisują tagi jako listę albo jako tekst rozdzielony przecinkami, czasem ze znakiem <c>#</c>.</summary>
    private static string[] ReadTags(YamlNode? node)
    {
        var values = node switch
        {
            YamlSequenceNode list => list.Children.OfType<YamlScalarNode>().Select(v => v.Value ?? ""),
            YamlScalarNode { Value: { } text } => text.Split(','),
            _ => [],
        };
        return [.. values.Select(t => t.Trim().TrimStart('#')).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    private static ScrivenerLink? ReadLink(YamlMappingNode? fields) =>
        Scalar(fields, "uuid") is { Length: > 0 } id
            ? new ScrivenerLink(Scalar(fields, "project") ?? "", id, Scalar(fields, "last_sync"), Scalar(fields, "sync_hash"))
            : null;
}
