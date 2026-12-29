using System.Text;

using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Project.Services;

/// <summary>The one rule for names as people type them: of labels, statuses, keywords, fields and titles.</summary>
public sealed class ProjectNames
{
    /// <summary>Whether two names mean the same thing: without regard to case, surrounding spaces and the way accents are encoded.</summary>
    public bool Same(string? a, string? b) => a is not null && b is not null && string.Equals(Key(a), Key(b), StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether two lists hold the same names, in any order.</summary>
    public bool SameSet(IEnumerable<string> a, IEnumerable<string> b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        return a.Select(Key).ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(b.Select(Key));
    }

    /// <summary>The definition with this name; <c>null</c> when there is none.</summary>
    public NamedDefinition? Find(IEnumerable<NamedDefinition> definitions, string name)
    {
        ArgumentNullException.ThrowIfNull(definitions);

        return definitions.FirstOrDefault(d => Same(d.Title, name));
    }

    /// <summary>The name without what the comparison ignores, except for case.</summary>
    private static string Key(string name) => name.Trim().Normalize(NormalizationForm.FormC);
}