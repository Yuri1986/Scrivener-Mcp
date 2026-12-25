using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Storage.Models;

using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Scrivener.Wiki.Storage.Services;

public sealed class WikiArticleReader : IWikiArticleReader
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, throwOnInvalidBytes: true);

    private readonly IFrontMatter _frontMatter;
    private readonly WikiArticleParts _parts;

    public WikiArticleReader(IFrontMatter frontMatter, IYamlText yaml)
    {
        ArgumentNullException.ThrowIfNull(frontMatter);
        ArgumentNullException.ThrowIfNull(yaml);

        _frontMatter = frontMatter;
        _parts = new WikiArticleParts(this, frontMatter, yaml);
    }

    public WikiArticle Parse(string path, byte[] content)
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

        var name = Path.GetFileNameWithoutExtension(path);
        var (length, yaml) = _frontMatter.Find(text);
        YamlNode? root;
        try
        {
            root = length > 0 ? LoadYaml(yaml) : null;
        }
        catch (YamlException e)
        {
            return new WikiArticle(_parts, path, hasBom, text[..length], text[length..]) { Title = name, FrontMatterError = e.Message };
        }

        // Two horizontal rules in the content look like front matter, but there are no fields between them.
        if (length == 0 || root is not (null or YamlMappingNode))
        {
            return new WikiArticle(_parts, path, hasBom, "", text) { Title = name };
        }

        var fields = root as YamlMappingNode;
        return new WikiArticle(_parts, path, hasBom, text[..length], text[length..])
        {
            Fields = fields,
            Title = Scalar(fields, "title") is { Length: > 0 } title ? title : name,
            Summary = Scalar(fields, "summary") ?? "",
            Tags = ReadTags(Field(fields, "tags")),
            Link = ReadLink(Field(fields, "scrivener") as YamlMappingNode),
        };
    }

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