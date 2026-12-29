using Scrivener.Mcp.Updates.Models;

namespace Scrivener.Mcp.Updates.Abstractions;

internal interface IUpdaterFactory
{
    /// <summary>The updater of the running server.</summary>
    /// <param name="options">The channel and the token from the settings.</param>
    IUpdater Create(UpdateOptions options);
}