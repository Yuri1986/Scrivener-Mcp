using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Project.Services;

/// <summary>Finds documents by their label, status, keyword and custom fields.</summary>
public sealed class MetadataQuery
{
    private readonly IProjectNames _names;

    public MetadataQuery(IProjectNames names)
    {
        ArgumentNullException.ThrowIfNull(names);

        _names = names;
    }

    /// <summary>The documents that meet all the given conditions, without the trash.</summary>
    public IReadOnlyList<BinderItem> Find(ScrivenerProject project, MetadataConditions conditions)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(conditions);

        var (label, status, keyword, customField, customValue) = conditions;
        if (label is null && status is null && keyword is null && customField is null)
        {
            throw new ScrivenerException("Provide at least one condition: label, status, keyword or customField.");
        }

        var d = project.Definitions;
        // A typo in a name should be an error, not an empty result.
        Known(label, d.Labels.Select(x => x.Title), "label");
        Known(status, d.Statuses.Select(x => x.Title), "status");
        Known(keyword, d.Keywords.Select(x => x.Title), "keyword");
        Known(customField, d.CustomFields.Select(x => x.Title), "custom field");

        return [.. project.Items()
            .Where(i => label is null || Same(d.Label(i), label))
            .Where(i => status is null || Same(d.Status(i), status))
            .Where(i => keyword is null || d.KeywordsOf(i).Any(k => Same(k, keyword)))
            .Where(i => customField is null || (d.CustomMetadataOf(i).TryGetValue(customField.Trim(), out var value)
                && (customValue is null || Same(value, customValue))))];
    }

    private void Known(string? value, IEnumerable<string> names, string kind)
    {
        var available = names.ToList();
        if (value is not null && !available.Exists(n => Same(n, value)))
        {
            throw new ScrivenerException($"There is no {kind} “{value}”. Available: {string.Join(", ", available)}.");
        }
    }

    private bool Same(string? a, string b) => a is not null && _names.Same(a, b);
}