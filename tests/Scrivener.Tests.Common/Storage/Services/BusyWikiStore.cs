using Scrivener.Wiki.Dialects.Abstractions;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Storage.Models;

namespace Scrivener.Tests.Common.Storage.Services;

/// <summary>A wiki whose author saves an article right after the server has read it, every time.</summary>
public sealed class BusyWikiStore : IWikiStore
{
    public const string Added = "\nA line the author added meanwhile.\n";

    private readonly IWikiStore _inner;
    private readonly string _file;
    private readonly string _path;

    /// <param name="inner">The wiki.</param>
    /// <param name="path">The article the author keeps saving, as the wiki names it.</param>
    /// <param name="file">The file of that article.</param>
    public BusyWikiStore(IWikiStore inner, string path, string file)
    {
        _inner = inner;
        _path = path;
        _file = file;
    }

    public IWikiDialect Dialect => _inner.Dialect;

    public IReadOnlyList<string> List() => _inner.List();

    public IReadOnlyList<string> Images() => _inner.Images();

    public byte[]? ReadImage(string path, long maxBytes) => _inner.ReadImage(path, maxBytes);

    public bool Exists(string path) => _inner.Exists(path);

    public WikiArticle Read(string path)
    {
        var article = _inner.Read(path);
        if (path == _path)
        {
            File.AppendAllText(_file, Added);
        }

        return article;
    }
}