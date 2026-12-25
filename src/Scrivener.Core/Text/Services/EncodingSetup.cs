using System.Text;

namespace Scrivener.Core.Text.Services;

/// <summary>
/// Registers <see cref="CodePagesEncodingProvider"/> to decode RTF saved in Windows code pages
/// (e.g. 1250, 1252). The call is idempotent and thread-safe.
/// </summary>
public static class EncodingSetup
{
    private static int s_registered;

    public static void EnsureRegistered()
    {
        if (Interlocked.Exchange(ref s_registered, 1) == 0)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }
    }

    /// <summary>Returns the encoding of a code page (e.g. from <c>\ansicpg1250</c>).</summary>
    public static Encoding GetCodePage(int codePage)
    {
        EnsureRegistered();
        return Encoding.GetEncoding(codePage);
    }
}