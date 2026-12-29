using Scrivener.Mcp.Updates.Abstractions;
using Scrivener.Mcp.Updates.Models;

namespace Scrivener.Tests.Common.Updates.Services;

/// <summary>The settings a test gives, instead of the ones read from files next to the exe.</summary>
internal sealed class FixedUpdateSettings : IUpdateSettings
{
    private readonly UpdateOptions _options;

    public FixedUpdateSettings(UpdateOptions options) => _options = options;

    public UpdateOptions Load(TextWriter output) => _options;
}