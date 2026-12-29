using Scrivener.Core.Project.Abstractions;

namespace Scrivener.Core.Project.Services;

public sealed class ScrivenerIds : IScrivenerIds
{
    public string Create() => Guid.NewGuid().ToString("D").ToUpperInvariant();

    public bool IsValid(string? text) => Guid.TryParseExact(text, "D", out _);
}