using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Writing.Models;

/// <summary>Where a new document goes in the server's folder.</summary>
/// <param name="Folder">The existing folder; <c>null</c> when the server's folder does not exist yet.</param>
/// <param name="NewFolder">Title of the subfolder to create; <c>null</c> when none is needed.</param>
public sealed record PagePlace(BinderItem? Folder, string? NewFolder);