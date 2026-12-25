using Scrivener.Core.Common.Exceptions;
using Scrivener.Wiki.Dialects.Abstractions;

namespace Scrivener.Wiki.Dialects.Services;

public sealed class WikiDialects : IWikiDialects
{
    private readonly IWikiDialect[] _all;

    public WikiDialects(MarkdownDialect markdown, IEnumerable<IWikiDialect> dialects)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        ArgumentNullException.ThrowIfNull(dialects);

        Plain = markdown;
        _all = [.. dialects];
    }

    public IWikiDialect Plain { get; }

    public IWikiDialect Named(string name) =>
        _all.FirstOrDefault(d => string.Equals(d.Name, name.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? throw new ScrivenerException($"Unknown wiki dialect: “{name}”. Available: {string.Join(", ", _all.Select(d => d.Name))}.");
}