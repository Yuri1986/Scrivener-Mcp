namespace Scrivener.Core.Rtf.Models;

/// <summary>One place in <see cref="RtfTextView"/> that changes.</summary>
/// <param name="From">First removed element.</param>
/// <param name="To">End of the removed elements; the same as <paramref name="From"/> when nothing is removed.</param>
/// <param name="Added">Text to put there.</param>
internal sealed record RtfHunk(int From, int To, string Added);