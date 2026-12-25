namespace Scrivener.Core.Rtf.Models;

/// <summary>Comment or footnote from <c>content.comments</c>.</summary>
public sealed record DocumentComment(string Id, bool IsFootnote, string Text);