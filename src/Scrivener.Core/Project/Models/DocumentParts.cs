namespace Scrivener.Core.Project.Models;

/// <summary>What is shown of a document besides its content.</summary>
[Flags]
public enum DocumentParts
{
    None = 0,
    Synopsis = 1,
    Notes = 2,
}