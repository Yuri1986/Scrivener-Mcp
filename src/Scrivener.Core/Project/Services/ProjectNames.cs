using System.Text;

using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Project.Services;

public sealed class ProjectNames : IProjectNames
{
    public bool Same(string? a, string? b) => a is not null && b is not null && string.Equals(Key(a), Key(b), StringComparison.OrdinalIgnoreCase);

    public bool SameSet(IEnumerable<string> a, IEnumerable<string> b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        return a.Select(Key).ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(b.Select(Key));
    }

    public NamedDefinition? Find(IEnumerable<NamedDefinition> definitions, string name)
    {
        ArgumentNullException.ThrowIfNull(definitions);

        return definitions.FirstOrDefault(d => Same(d.Title, name));
    }

    /// <summary>The name without what the comparison ignores, except for case.</summary>
    private static string Key(string name) => name.Trim().Normalize(NormalizationForm.FormC);
}
