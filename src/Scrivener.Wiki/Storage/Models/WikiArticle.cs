using System.Globalization;
using System.Security.Cryptography;
using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Text.Models;

using YamlDotNet.RepresentationModel;

namespace Scrivener.Wiki.Storage.Models;

/// <summary>
/// Wiki article: optional YAML front matter and Markdown content. Keeps the original text, so reading normalizes nothing.
/// </summary>
public sealed class WikiArticle
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, throwOnInvalidBytes: true);

    private readonly WikiArticleParts _parts;

    internal WikiArticle(WikiArticleParts parts, string path, bool hasBom, string frontMatter, string body)
    {
        _parts = parts;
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

    /// <summary>The fields of the front matter; <c>null</c> when there is none or it is unreadable.</summary>
    internal YamlMappingNode? Fields { get; init; }

    /// <summary>The <c>title</c> field, or the file name when there is none.</summary>
    public string Title { get; internal init; } = "";

    public string Summary { get; internal init; } = "";

    /// <summary>Tags from front matter. The dialect recognizes tags in the content.</summary>
    public IReadOnlyList<string> Tags { get; internal init; } = [];

    public ScrivenerLink? Link { get; internal init; }

    /// <summary>Why the front matter is unreadable; <c>null</c> when it is valid or absent.</summary>
    public string? FrontMatterError { get; internal init; }

    /// <summary>File content. Without changes to the article it is identical to what was read.</summary>
    public byte[] ToBytes() => Bytes(Text);

    /// <summary>The article without the <c>scrivener:</c> block, with <c>\n</c> line endings: the basis of the hash and comparisons.</summary>
    public string Unlinked => _parts.FrontMatter.RemoveLink(Text).ReplaceLineEndings("\n");

    public string SyncHash => Hash(Unlinked);

    /// <summary>Whether the article read as <paramref name="unlinked"/> right after its last exchange, according to its <c>sync_hash</c>.</summary>
    public bool WasSyncedAs(string unlinked) => Link?.SyncHash == Hash(unlinked);

    /// <summary>The same article with a new link. The rest of the file stays unchanged, which is verified.</summary>
    public WikiArticle WithLink(string project, string documentId, DateTimeOffset time)
    {
        if (FrontMatterError is not null)
        {
            throw new ScrivenerException($"The front matter of the article {Path} is unreadable, so the link cannot be written to it. {FrontMatterError}");
        }

        var text = _parts.FrontMatter.SetLink(Text, Presence(FrontMatter.Length > 0),
        [
            new YamlField("project", project), new YamlField("uuid", documentId),
            new YamlField("last_sync", $"\"{time.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)}\""), new YamlField("sync_hash", SyncHash),
        ]);
        var linked = _parts.Reader.Parse(Path, Bytes(text));
        return linked.Link?.DocumentId == documentId && linked.Unlinked == Unlinked && SameFields(linked, "scrivener")
            ? linked
            : throw new ScrivenerException($"The front matter of the article {Path} is laid out in a way that makes it unsafe to add the link.");
    }

    /// <summary>The article with new content and fields. <c>null</c> leaves a field unchanged; other fields never change, which is verified.</summary>
    public WikiArticle With(string body, string? title, string? summary, IReadOnlyList<string>? tags)
    {
        var text = FrontMatter + body;
        var changed = new List<string>();
        Set("title", title, t => [$"title: {_parts.Yaml.Scalar(t)}"]);
        Set("summary", summary, s => s.Length == 0 ? null : [$"summary: {_parts.Yaml.Scalar(s)}"]);
        Set("tags", tags, t => t.Count == 0 ? null : ["tags:", .. t.Select(k => $"  - {_parts.Yaml.Scalar(k)}")]);
        var result = _parts.Reader.Parse(Path, Bytes(text));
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
                text = _parts.FrontMatter.SetField(text, Presence(text.Length > body.Length), name, lines(value));
                changed.Add(name);
            }
        }
    }

    private static FrontMatterPresence Presence(bool exists) => exists ? FrontMatterPresence.Present : FrontMatterPresence.Absent;

    private bool SameFields(WikiArticle other, params string[] except)
    {
        return Others(Fields).SequenceEqual(Others(other.Fields));

        IEnumerable<KeyValuePair<YamlNode, YamlNode>> Others(YamlMappingNode? node) =>
            (node?.Children ?? Enumerable.Empty<KeyValuePair<YamlNode, YamlNode>>()).Where(f => f.Key is not YamlScalarNode { Value: { } key } || !except.Contains(key));
    }

    public WikiArticle WithoutLink() => _parts.Reader.Parse(Path, Bytes(_parts.FrontMatter.RemoveLink(Text)));

    private byte[] Bytes(string text) => [.. HasBom ? Encoding.UTF8.Preamble : [], .. StrictUtf8.GetBytes(text)];

    private static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}