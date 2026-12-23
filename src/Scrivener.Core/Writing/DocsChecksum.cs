using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;

namespace Scrivener.Core.Writing;

/// <summary>Plik <c>Files/Data/docs.checksum</c>: posortowane linie <c>UUID/plik=sha1</c> (docs/FORMAT.md, 6).</summary>
internal static class DocsChecksum
{
    public const string Path = "Files/Data/docs.checksum";
    private const string DataPrefix = "Files/Data/";

    public static byte[] Update(byte[] current, IEnumerable<FileChange> changes)
    {
        var entries = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in Encoding.UTF8.GetString(current).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = line.LastIndexOf('=');
            if (separator < 0)
            {
                throw new ScrivenerException("Plik docs.checksum ma nieznany format, więc zapis jest wstrzymany.");
            }

            entries[line[..separator]] = line[(separator + 1)..];
        }

        foreach (var change in changes.Where(c => c.Path.StartsWith(DataPrefix, StringComparison.Ordinal)
            // Tego pliku Scrivener nie obejmuje sumą kontrolną.
            && !c.Path.EndsWith("/content.styles", StringComparison.Ordinal)))
        {
            var key = change.Path[DataPrefix.Length..];
            if (change.After is null)
            {
                entries.Remove(key);
            }
            else
            {
                entries[key] = Sha1(change.After);
            }
        }

        return Encoding.UTF8.GetBytes(string.Concat(entries.Select(e => $"{e.Key}={e.Value}\n")));
    }

    [SuppressMessage("Security", "CA5350", Justification = "Format Scrivenera wymaga SHA-1; to suma kontrolna, nie zabezpieczenie.")]
    private static string Sha1(byte[] content) => Convert.ToHexStringLower(SHA1.HashData(content));
}
