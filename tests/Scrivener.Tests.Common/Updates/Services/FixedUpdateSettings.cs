using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Abstractions;

namespace Scrivener.Tests.Common.Updates.Services;

/// <summary>The settings a test gives, instead of the ones read from files next to the exe.</summary>
internal sealed class FixedUpdateSettings : IUpdateSettings
{
    private readonly ServerOptions _options;

    public FixedUpdateSettings(ServerOptions options) => _options = options;

    public ServerOptions Load(TextWriter output) => _options;
}