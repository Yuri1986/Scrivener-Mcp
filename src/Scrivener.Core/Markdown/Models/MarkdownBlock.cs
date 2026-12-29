using Scrivener.Core.Rtf.Models;

namespace Scrivener.Core.Markdown.Models;

/// <summary>
/// A Markdown paragraph. <c>Level</c> is the heading level from 1 or the list nesting from 0, <c>List</c> the number of the list
/// (a nested one has its own), and <c>Number</c> the number of an ordered list item.
/// </summary>
public sealed record MarkdownBlock(BlockKind Kind, string Source, IReadOnlyList<RtfRun> Runs, int Level = 0, int List = 0, int Number = 0)
{
    /// <summary>Cells of a table row. The first row has <c>Number</c> 0 and is the header.</summary>
    public IReadOnlyList<IReadOnlyList<RtfRun>> Cells { get; init; } = [];

    public bool IsLastRow { get; init; }

    /// <summary>First source line, from 0.</summary>
    public int FirstLine { get; init; }

    /// <summary>Last source line; the continuation of a list item may take several.</summary>
    public int LastLine { get; init; }
}