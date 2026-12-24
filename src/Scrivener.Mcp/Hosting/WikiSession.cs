using Microsoft.Extensions.Options;
using Scrivener.Core;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;
using Scrivener.Wiki;

namespace Scrivener.Mcp.Hosting;

/// <summary>The configured wiki. Only a tool that uses it reports a configuration error, so that work on the project is not blocked.</summary>
public sealed class WikiSession(IOptions<ServerOptions> options)
{
    public T Use<T>(Func<IWikiStore, T> operation) => ProjectSession.Guard(() =>
        string.IsNullOrWhiteSpace(options.Value.WikiRoot)
            ? throw new ScrivenerException("WikiRoot is not configured, so the wiki is not available.")
            : operation(new FileWikiStore(options.Value.WikiRoot, WikiDialects.Get(options.Value.WikiDialect))));

    public IReadOnlyList<string> Warnings()
    {
        if (options.Value.WikiRoot is not { } root || string.IsNullOrWhiteSpace(root))
        {
            return [];
        }

        var warnings = new List<string>();
        try
        {
            _ = new FileWikiStore(root);
            WikiDialects.Get(options.Value.WikiDialect);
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
