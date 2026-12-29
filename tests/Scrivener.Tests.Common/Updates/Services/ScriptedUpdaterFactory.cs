using Scrivener.Mcp.Updates.Abstractions;
using Scrivener.Mcp.Updates.Models;

namespace Scrivener.Tests.Common.Updates.Services;

/// <summary>Creates the updater a test describes, for the settings the command passes.</summary>
internal sealed class ScriptedUpdaterFactory : IUpdaterFactory
{
    private readonly Func<UpdateOptions, IUpdater> _create;

    public ScriptedUpdaterFactory(Func<UpdateOptions, IUpdater> create) => _create = create;

    public IUpdater Create(UpdateOptions options) => _create(options);
}