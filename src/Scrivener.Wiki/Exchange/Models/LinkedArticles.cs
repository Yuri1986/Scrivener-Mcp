using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Wiki.Dialects.Abstractions;
using Scrivener.Wiki.Dialects.Models;
using Scrivener.Wiki.Exchange.Services;
using Scrivener.Wiki.Storage.Abstractions;

namespace Scrivener.Wiki.Exchange.Models;

/// <summary>Articles linked to documents of the project: the targets that Scrivener's internal links can lead to.</summary>
public sealed class LinkedArticles
{
    // In RTF an image takes twice the space of its file, and every change of the document makes a backup.
    private const long MaxImageBytes = 10 * 1024 * 1024;

    private readonly ScrivenerProject _project;
    private readonly IWikiStore _store;
    private readonly IMarkdownMerge _merge;
    private readonly Lazy<IReadOnlyList<string>> _articles;
    private readonly Lazy<IReadOnlyList<string>> _images;
    private readonly Dictionary<string, bool> _readable = [];
    private readonly Dictionary<string, string> _documents = new(StringComparer.OrdinalIgnoreCase);

    public LinkedArticles(ScrivenerProject project, IWikiStore store, IMarkdownMerge merge)
    {
        _project = project;
        _store = store;
        _merge = merge;
        _articles = new(store.List);
        _images = new(store.Images);
        foreach (var item in project.Items())
        {
            if (project.Definitions.WikiPath(item) is { } path)
            {
                _documents.TryAdd(path, item.Id);
            }
        }
    }

    public ArticleView View(string path, string body) => new(this, path, body, _merge);

    /// <summary>UUID of the document the link leads to; <c>null</c> when the article is not in the project.</summary>
    internal string? Document(WikiLink link, string from) =>
        _documents.Count > 0 && _store.Dialect.Resolve(link, from, _articles.Value) is { } path ? _documents.GetValueOrDefault(path) : null;

    /// <summary>Path of an image that can be embedded; <c>null</c> when it does not exist, is too large or is damaged.</summary>
    internal string? ImagePath(WikiLink image, string from)
    {
        if (_store.Dialect.ResolveImage(image, from, _images.Value) is not { } path)
        {
            return null;
        }

        if (!_readable.TryGetValue(path, out var isReadable))
        {
            _readable[path] = isReadable = Image(path) is not null;
        }

        return isReadable ? path : null;
    }

    internal RtfImage? Image(string path) => _store.ReadImage(path, MaxImageBytes) is { } content ? RtfImage.Read(content) : null;

    internal string? Path(string documentId) => _documents.FirstOrDefault(d => string.Equals(d.Value, documentId, StringComparison.OrdinalIgnoreCase)).Key;

    internal IReadOnlyList<string> Paths => _articles.Value;

    internal IWikiDialect Dialect => _store.Dialect;

    internal StyleSheet Styles => _project.Styles;
}