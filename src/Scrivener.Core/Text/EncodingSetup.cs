using System.Text;

namespace Scrivener.Core.Text;

/// <summary>
/// Rejestruje <see cref="CodePagesEncodingProvider"/>, żeby dekodować RTF zapisany w stronach
/// kodowych Windows (np. 1250, 1252). Wywołanie jest idempotentne i bezpieczne wątkowo.
/// </summary>
public static class EncodingSetup
{
    private static int registered;

    public static void EnsureRegistered()
    {
        if (Interlocked.Exchange(ref registered, 1) == 0)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }
    }

    /// <summary>Zwraca kodowanie dla strony kodowej (np. z <c>\ansicpg1250</c>).</summary>
    public static Encoding GetCodePage(int codePage)
    {
        EnsureRegistered();
        return Encoding.GetEncoding(codePage);
    }
}
