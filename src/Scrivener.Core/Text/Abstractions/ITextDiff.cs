using Scrivener.Core.Text.Models;

namespace Scrivener.Core.Text.Abstractions;

/// <summary>Difference between two texts.</summary>
public interface ITextDiff
{
    /// <summary>
    /// An empty result means identical texts. Lines: <c>- </c> removed, <c>+ </c> added, <c>~ </c> changed, with the insertions
    /// <c>[-removed-]</c> and <c>{+added+}</c>; <c>¶</c> is a paragraph boundary.
    /// </summary>
    string Render(string before, string after);

    List<DiffPiece> Compare(string[] before, string[] after);

    /// <summary>Compares word by word. Punctuation marks, spaces and line feeds are pieces of their own.</summary>
    List<DiffPiece> CompareWords(string before, string after);
}