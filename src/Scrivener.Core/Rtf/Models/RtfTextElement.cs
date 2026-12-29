namespace Scrivener.Core.Rtf.Models;

/// <summary>One character of <see cref="RtfTextView"/> and the units it stands for.</summary>
internal sealed record RtfTextElement(char Value, int FirstUnit, int LastUnit);