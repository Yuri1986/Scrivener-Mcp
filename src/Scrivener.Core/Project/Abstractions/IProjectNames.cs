using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Project.Abstractions;

/// <summary>The one rule for names as people type them: of labels, statuses, keywords, fields and titles.</summary>
public interface IProjectNames
{
    /// <summary>Whether two names mean the same thing: without regard to case, surrounding spaces and the way accents are encoded.</summary>
    bool Same(string? a, string? b);

    /// <summary>Whether two lists hold the same names, in any order.</summary>
    bool SameSet(IEnumerable<string> a, IEnumerable<string> b);

    /// <summary>The definition with this name; <c>null</c> when there is none.</summary>
    NamedDefinition? Find(IEnumerable<NamedDefinition> definitions, string name);
}