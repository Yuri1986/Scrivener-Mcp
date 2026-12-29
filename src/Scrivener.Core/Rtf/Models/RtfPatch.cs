namespace Scrivener.Core.Rtf.Models;

/// <summary>A change of the RTF source: the range to cut out and the code to put in its place.</summary>
internal sealed record RtfPatch(int Start, int End, string Code);