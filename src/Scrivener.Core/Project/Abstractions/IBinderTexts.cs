using Scrivener.Core.Project.Services;

namespace Scrivener.Core.Project.Abstractions;

/// <summary>The structure of the project as text.</summary>
public interface IBinderTexts
{
    /// <summary>The structure with the word count, label, status, synopsis and first sentence of each document. Without the trash.</summary>
    string Overview(ScrivenerProject project);

    /// <summary>The binder tree with titles, types and UUIDs, including the trash.</summary>
    /// <param name="project">Project.</param>
    /// <param name="folder">UUID, title or path of a folder; nothing = the whole project.</param>
    /// <param name="depth">How many levels deep; 0 = no limit.</param>
    string Tree(ScrivenerProject project, string? folder, int depth);
}
