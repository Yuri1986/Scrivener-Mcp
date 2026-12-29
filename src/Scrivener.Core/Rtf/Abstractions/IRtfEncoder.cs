namespace Scrivener.Core.Rtf.Abstractions;

/// <summary>Writes text as RTF source. Every writer of RTF asks here, so that they all escape the same way.</summary>
public interface IRtfEncoder
{
    /// <summary>The RTF source of a text within one paragraph.</summary>
    /// <param name="text">Text. A tab becomes <c>\tab</c>; other control characters, line feeds included, are left out.</param>
    /// <param name="unicodeSkip">How many characters a reader skips after <c>\u</c>: the <c>\uc</c> value in force at that place.</param>
    string Encode(string text, int unicodeSkip);
}
