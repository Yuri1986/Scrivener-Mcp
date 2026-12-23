using System.Text;
using System.Text.RegularExpressions;
using Scrivener.Core;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Scrivener.Wiki;

/// <summary>Powiązanie z dokumentem Scrivenera zapisane we front-matter pod kluczem <c>scrivener</c>.</summary>
public sealed record ScrivenerLink(string Project, string DocumentId, string? LastSync, string? SyncHash);

/// <summary>
/// Artykuł wiki: opcjonalny front-matter YAML i treść Markdown. Przechowuje oryginalny tekst, więc odczyt niczego nie normalizuje.
/// </summary>
public sealed partial class WikiArticle
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, throwOnInvalidBytes: true);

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
        var match = FrontMatterPattern().Match(text);
        var length = match.Length;
        YamlNode? root;
        try
        {
            root = length > 0 ? LoadYaml(match.Groups["yaml"].Value) : null;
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
            Title = Scalar(fields, "title") is { Length: > 0 } title ? title : name,
            Summary = Scalar(fields, "summary") ?? "",
            Tags = ReadTags(Field(fields, "tags")),
            Link = ReadLink(Field(fields, "scrivener") as YamlMappingNode),
        };
    }

    /// <summary>Zawartość pliku. Bez zmian w artykule jest identyczna z odczytaną.</summary>
    public byte[] ToBytes() => [.. HasBom ? Encoding.UTF8.Preamble : [], .. StrictUtf8.GetBytes(Text)];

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

    [GeneratedRegex(@"\A---[ \t]*\r?\n(?<yaml>(?:.*?\n)??)(?:---|\.\.\.)[ \t]*(?:\r?\n|\z)", RegexOptions.Singleline)]
    private static partial Regex FrontMatterPattern();
}
