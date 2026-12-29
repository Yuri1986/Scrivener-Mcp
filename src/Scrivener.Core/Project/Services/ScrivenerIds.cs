
namespace Scrivener.Core.Project.Services;

/// <summary>The identifiers Scrivener gives to projects and binder items: UUIDs with dashes, written in upper case.</summary>
public sealed class ScrivenerIds
{
    public string Create() => Guid.NewGuid().ToString("D").ToUpperInvariant();

    /// <summary>Whether the text has the form of such an identifier. Only then may it become part of a path.</summary>
    public bool IsValid(string? text) => Guid.TryParseExact(text, "D", out _);
}