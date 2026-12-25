using Scrivener.Mcp.Updates.Services;

namespace Scrivener.Mcp.Updates.Abstractions;

internal interface IUpdaterFactory
{
    /// <summary>The updater of the running server.</summary>
    /// <param name="token">GitHub token from the settings; needed only for a private repository.</param>
    Updater Create(string? token);
}