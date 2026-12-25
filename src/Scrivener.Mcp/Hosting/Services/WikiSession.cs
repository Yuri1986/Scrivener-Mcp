using Microsoft.Extensions.Options;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Services;
using Scrivener.Wiki.Dialects.Services;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Storage.Services;


namespace Scrivener.Mcp.Hosting.Services;

/// <summary>The configured wiki. Only a tool that uses it reports a configuration error, so that work on the project is not blocked.</summary>
public sealed class WikiSession
{
    private readonly IOptions<ServerOptions> _options;

    public WikiSession(IOptions<ServerOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _options = options;
    }

    public T Use<T>(Func<IWikiStore, T> operation) => ProjectSession.Guard(() =>
        string.IsNullOrWhiteSpace(_options.Value.WikiRoot)
            ? throw new ScrivenerException("WikiRoot is not configured, so the wiki is not available.")
            : operation(new FileWikiStore(_options.Value.WikiRoot, WikiDialects.Get(_options.Value.WikiDialect))));

    public IReadOnlyList<string> Warnings()
    {
        if (_options.Value.WikiRoot is not { } root || string.IsNullOrWhiteSpace(root))
        {
            return [];
        }

        var warnings = new List<string>();
        try
        {
            _ = new FileWikiStore(root);
            WikiDialects.Get(_options.Value.WikiDialect);
        }
        catch (ScrivenerException e)
        {
            warnings.Add(e.Message);
        }

        if (PathGuard.IsSynchronized(Path.GetFullPath(root)))
        {
            warnings.Add("The wiki lies in a synced folder (OneDrive or Dropbox). Syncing may create its own conflict copies.");
        }

        return warnings;
    }
}