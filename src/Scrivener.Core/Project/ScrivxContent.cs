using Scrivener.Core.Model;

namespace Scrivener.Core.Project;

/// <summary>The content of a <c>.scrivx</c> file that the server needs.</summary>
internal sealed record ScrivxContent(string Identifier, IReadOnlyList<BinderItem> Roots, ProjectDefinitions Definitions)
{
    public IEnumerable<BinderItem> Items => Roots.SelectMany(r => r.SelfAndDescendants());
}