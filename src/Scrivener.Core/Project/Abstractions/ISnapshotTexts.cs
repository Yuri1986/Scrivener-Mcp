using Scrivener.Core.Project.Services;

namespace Scrivener.Core.Project.Abstractions;

/// <summary>The snapshots the author saved in Scrivener, as text.</summary>
public interface ISnapshotTexts
{
    /// <summary>Snapshots of one document or the whole project, from the oldest: identifier, date, title and word count.</summary>
    /// <param name="project">Project.</param>
    /// <param name="document">UUID, title or path of a document; nothing = the whole project.</param>
    string List(ScrivenerProject project, string? document);

    /// <summary>Content of a snapshot as Markdown, with the footnotes and comments of that time.</summary>
    string Read(ScrivenerProject project, string snapshotId);

    /// <summary>What has changed in a document since a snapshot: text, footnotes and comments, without formatting.</summary>
    string Compare(ScrivenerProject project, string snapshotId);
}
