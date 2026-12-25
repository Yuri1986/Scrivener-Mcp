using Scrivener.Core.Configuration.Models;

namespace Scrivener.Mcp.Updates.Abstractions;

internal interface IUpdateSettings
{
    /// <summary>
    /// The settings an update from a terminal needs. A damaged settings file must not block a repair, so what remains then are
    /// environment variables and default values, and <paramref name="output"/> gets a warning.
    /// </summary>
    ServerOptions Load(TextWriter output);
}