using System.Text;

using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Project.Services;

public sealed class ProjectNames : IProjectNames
{
    public bool Same(string? a, string? b) => a is not null && b is not null && string.Equals(
        a.Trim().Normalize(NormalizationForm.FormC), b.Trim().Normalize(NormalizationForm.FormC), StringComparison.OrdinalIgnoreCase);

    public NamedDefinition? Find(IEnumerable<NamedDefinition> definitions, string name)
    {
        ArgumentNullException.ThrowIfNull(definitions);

        return definitions.FirstOrDefault(d => Same(d.Title, name));
    }
}