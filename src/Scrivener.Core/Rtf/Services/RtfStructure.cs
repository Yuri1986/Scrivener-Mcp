using Scrivener.Core.Text.Services;

namespace Scrivener.Core.Rtf.Services;

/// <summary>Compares RTF documents apart from their text.</summary>
public sealed class RtfStructure
{
    private readonly CodePages _codePages;

    public RtfStructure(CodePages codePages)
    {
        ArgumentNullException.ThrowIfNull(codePages);

        _codePages = codePages;
    }

    /// <summary>
    /// Whether two documents differ only in their plain text and paragraph ends. Formatting, links, comment and footnote anchors, images,
    /// tables and Scrivener's markers must be the same, and every link or annotation that had text must still have some.
    /// </summary>
    public bool IsSame(byte[] before, byte[] after)
    {
        try
        {
            return new RtfTextMapReader(_codePages, before).Read().Structure == new RtfTextMapReader(_codePages, after).Read().Structure;
        }
        catch (InvalidDataException)
        {
            // What cannot be read cannot be shown to be the same.
            return false;
        }
    }
}