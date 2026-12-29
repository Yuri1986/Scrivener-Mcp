using Scrivener.Core.Project.Models;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Abstractions;

/// <summary>Keeps <c>Files/search.indexes</c> in step with a change. This is derived data, never a source of content.</summary>
public interface ISearchIndex
{
    /// <summary>
    /// Applies the given file and binder changes to the index and leaves the entries of other documents alone.
    /// Returns <c>null</c> when the index stays as it is, and when it cannot be read: it must not block the writing of the actual data.
    /// </summary>
    /// <param name="current">Current index.</param>
    /// <param name="changes">Changes of project files.</param>
    /// <param name="before">Binder before the change.</param>
    /// <param name="after">Binder after the change.</param>
    /// <param name="read">Reads a file in its state after the change.</param>
    byte[]? Update(byte[] current, IReadOnlyList<FileChange> changes, ScrivxContent before, ScrivxContent after, Func<string, byte[]?> read);
}