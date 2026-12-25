using System.Globalization;
using System.Security.Cryptography;
using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Text.Models;
using Scrivener.Wiki.Storage.Services;

using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Scrivener.Wiki.Storage.Models;

/// <summary>
/// Wiki article: optional YAML front matter and Markdown content. Keeps the original text, so reading normalizes nothing.
/// </summary>
public sealed class WikiArticle
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, throwOnInvalidBytes: true);

    private YamlMappingNode? _fields;

    private WikiArticle(string path, bool hasBom, string frontMatter, string body)
    {
        Path = path;
        HasBom = hasBom;
        FrontMatter = frontMatter;
        Body = body;
    }

    /// <summary>Path relative to the wiki directory, with <c>/</c>.</summary>
    public string Path { get; }

    public bool HasBom { get; }

    /// <summary>Front matter literally, including the <c>---</c> lines; empty when there is none.</summary>
    public string FrontMatter { get; }

    public string Body { get; }

    public string Text => FrontMatter + Body;

    /// <summary>The <c>title</c> field, or the file name when there is none.</summary>
    public string Title { get; private init; } = "";

    public string Summary { get; private init; } = "";

    /// <summary>Tags from front matter. The dialect recognizes tags in the content.</summary>
    public IReadOnlyList<string> Tags { get; private init; } = [];

    public ScrivenerLink? Link { get; private init; }

    /// <summary>Why the front matter is unreadable; <c>null</c> when it is valid or absent.</summary>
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
            throw new ScrivenerException($"The article {path} is not encoded in UTF-8.", e);
        }

        var name = System.IO.Path.GetFileNameWithoutExtension(path);
        var (length, yaml) = Core.Text.Services.FrontMatter.Find(text);
        YamlNode? root;
        try
        {
            root = length > 0 ? LoadYaml(yaml) : null;
        }
        catch (YamlException e)
        {
            return new WikiArticle(path, hasBom, text[..length], text[length..]) { Title = name, FrontMatterError = e.Message };
        }

        // Two horizontal rules in the content look like front matter, but there are no fields between them.
        if (length == 0 || root is not (null or YamlMappingNode))
        {
            return new WikiArticle(path, hasBom, "", text) { Title = name };
        }

        var fields = root as YamlMappingNode;
        return new WikiArticle(path, hasBom, text[..length], text[length..])
        {
            _fields = fields,
            Title = Scalar(fields, "title") is { Length: > 0 } title ? title : name,
            Summary = Scalar(fields, "summary") ?? "",
            Tags = ReadTags(Field(fields, "tags")),
            Link = ReadLink(Field(fields, "scrivener") as YamlMappingNode),
        };
    }

    /// <summary>File content. Without changes to the article it is identical to what was read.</summary>
    public byte[] ToBytes() => Bytes(Text);

    /// <summary>The article without the <c>scrivener:</c> block, with <c>\n</c> line endings: the basis of the hash and comparisons.</summary>
    public string Unlinked => Core.Text.Services.FrontMatter.RemoveLink(Text).ReplaceLineEndings("\n");

    public string SyncHash => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Unlinked)));

    /// <summary>The same article with a new link. The rest of the file stays unchanged, which is verified.</summary>
    public WikiArticle WithLink(string project, string documentId, DateTimeOffset time)
    {
        if (FrontMatterError is not null)
        {
            throw new ScrivenerException($"The front matter of the article {Path} is unreadable, so the link cannot be written to it. {FrontMatterError}");
        }

        var text = Core.Text.Services.FrontMatter.SetLink(Text, Presence(FrontMatter.Length > 0),
        [
            new YamlField("project", project), new YamlField("uuid", documentId),
            new YamlField("last_sync", $"\"{time.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)}\""), new YamlField("sync_hash", SyncHash),
        ]);
        var linked = Parse(Path, Bytes(text));
        return linked.Link?.DocumentId == documentId && linked.Unlinked == Unlinked && SameFields(linked, "scrivener")
            ? linked
            : throw new ScrivenerException($"The front matter of the article {Path} is laid out in a way that makes it unsafe to add the link.");
    }

    /// <summary>The article with new content and fields. <c>null</c> leaves a field unchanged; other fields never change, which is verified.</summary>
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
            : throw new ScrivenerException($"The front matter of the article {Path} is laid out in a way that makes it unsafe to change the fields: {string.Join(", ", changed)}.");

        void Set<T>(string name, T? value, Func<T, IReadOnlyList<string>?> lines)
            where T : class
        {
            if (value is not null)
            {
                text = Core.Text.Services.FrontMatter.SetField(text, Presence(text.Length > body.Length), name, lines(value));
                changed.Add(name);
            }
        }
    }

    private static FrontMatterPresence Presence(bool exists) => exists ? FrontMatterPresence.Present : FrontMatterPresence.Absent;

    private bool SameFields(WikiArticle other, params string[] except)
    {
        return Others(_fields).SequenceEqual(Others(other._fields));

        IEnumerable<KeyValuePair<YamlNode, YamlNode>> Others(YamlMappingNode? node) =>
            (node?.Children ?? Enumerable.Empty<KeyValuePair<YamlNode, YamlNode>>()).Where(f => f.Key is not YamlScalarNode { Value: { } key } || !except.Contains(key));
    }

    public WikiArticle WithoutLink() => Parse(Path, Bytes(Core.Text.Services.FrontMatter.RemoveLink(Text)));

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

    /// <summary>Wiki tools write tags as a list or as comma-separated text, sometimes with a <c>#</c>.</summary>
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