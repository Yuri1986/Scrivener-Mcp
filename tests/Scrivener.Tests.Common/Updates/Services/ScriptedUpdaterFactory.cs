using Scrivener.Mcp.Updates.Abstractions;
using Scrivener.Mcp.Updates.Services;

namespace Scrivener.Tests.Common.Updates.Services;

/// <summary>Creates the updater a test describes, for the token the command passes.</summary>
internal sealed class ScriptedUpdaterFactory : IUpdaterFactory
{
    private readonly Func<string?, Updater> _create;

    public ScriptedUpdaterFactory(Func<string?, Updater> create) => _create = create;

    public Updater Create(string? token) => _create(token);
}