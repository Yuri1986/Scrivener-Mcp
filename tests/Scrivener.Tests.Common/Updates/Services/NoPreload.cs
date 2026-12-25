using Scrivener.Mcp.Updates.Abstractions;

namespace Scrivener.Tests.Common.Updates.Services;

/// <summary>Tests do not replace the running exe, so there is nothing to load in advance.</summary>
internal sealed class NoPreload : IAssemblyPreloader
{
    public void Preload()
    {
    }
}