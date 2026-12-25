namespace Scrivener.Wiki.Dialects.Models;

/// <summary>Link to another article.</summary>
/// <param name="Target">Target exactly as in the content, without the anchor.</param>
/// <param name="Text">Displayed text.</param>
public sealed record WikiLink(string Target, string Text);