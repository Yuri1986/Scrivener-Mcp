namespace Scrivener.Core.Project.Abstractions;

/// <summary>The identifiers Scrivener gives to projects and binder items: UUIDs with dashes, written in upper case.</summary>
public interface IScrivenerIds
{
    string Create();

    /// <summary>Whether the text has the form of such an identifier. Only then may it become part of a path.</summary>
    bool IsValid(string? text);
}