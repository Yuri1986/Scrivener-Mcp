using Scrivener.Core.Common.Exceptions;
using Scrivener.Wiki.Dialects.Abstractions;

namespace Scrivener.Wiki.Dialects.Services;

/// <summary>The dialects the server knows.</summary>
public sealed class WikiDialects
{
    private readonly IWikiDialect[] _all;

    public WikiDialects(MarkdownDialect markdown, IEnumerable<IWikiDialect> dialects)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        ArgumentNullException.ThrowIfNull(dialects);

        Plain = markdown;
        _all = [.. dialects];
    }

    /// <summary>Plain Markdown: the dialect that reads any wiki.</summary>
    public IWikiDialect Plain { get; }

    /// <summary>The dialect with this name. An unknown name is refused with the list of the available ones.</summary>
    public IWikiDialect Named(string name) =>
        _all.FirstOrDefault(d => string.Equals(d.Name, name.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? throw new ScrivenerException($"Unknown wiki dialect: “{name}”. Available: {string.Join(", ", _all.Select(d => d.Name))}.");
}