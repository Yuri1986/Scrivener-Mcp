using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Text.Abstractions;

namespace Scrivener.Core.Rtf.Services;

public sealed class RtfStructure : IRtfStructure
{
    private readonly ICodePages _codePages;

    public RtfStructure(ICodePages codePages)
    {
        ArgumentNullException.ThrowIfNull(codePages);

        _codePages = codePages;
    }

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