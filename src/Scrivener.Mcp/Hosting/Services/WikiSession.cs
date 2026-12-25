using Microsoft.Extensions.Options;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Mcp.Hosting.Abstractions;
using Scrivener.Wiki.Dialects.Abstractions;
using Scrivener.Wiki.Storage.Abstractions;


namespace Scrivener.Mcp.Hosting.Services;

/// <summary>The configured wiki. Only a tool that uses it reports a configuration error, so that work on the project is not blocked.</summary>
public sealed class WikiSession
{
    private readonly IOptions<ServerOptions> _options;
    private readonly IWikiStoreFactory _stores;
    private readonly IWikiDialects _dialects;
    private readonly IToolGuard _guard;
    private readonly IPathGuard _paths;

    public WikiSession(IOptions<ServerOptions> options, IWikiStoreFactory stores, IWikiDialects dialects, IToolGuard guard, IPathGuard paths)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(stores);
        ArgumentNullException.ThrowIfNull(dialects);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(paths);

        _options = options;
        _stores = stores;
        _dialects = dialects;
        _guard = guard;
        _paths = paths;
    }

    public T Use<T>(Func<IWikiStore, T> operation) => _guard.Run(() =>
        string.IsNullOrWhiteSpace(_options.Value.WikiRoot)
            ? throw new ScrivenerException("WikiRoot is not configured, so the wiki is not available.")
            : operation(_stores.Open(_options.Value.WikiRoot, _dialects.Named(_options.Value.WikiDialect))));

    public IReadOnlyList<string> Warnings()
    {
        if (_options.Value.WikiRoot is not { } root || string.IsNullOrWhiteSpace(root))
        {
            return [];
        }

        var warnings = new List<string>();
        try
        {
            _ = _stores.Open(root, _dialects.Plain);
            _dialects.Named(_options.Value.WikiDialect);
        }
        catch (ScrivenerException e)
        {
            warnings.Add(e.Message);
        }

        if (_paths.IsSynchronized(Path.GetFullPath(root)))
        {
            warnings.Add("The wiki lies in a synced folder (OneDrive or Dropbox). Syncing may create its own conflict copies.");
        }

        return warnings;
    }
}