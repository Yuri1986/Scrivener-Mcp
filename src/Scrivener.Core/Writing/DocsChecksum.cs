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
        var entries = Parse(current) ?? throw new ScrivenerException("Plik docs.checksum ma nieznany format, więc zapis jest wstrzymany.");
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

    /// <summary>Wpisy <c>UUID/plik</c> → SHA-1; <c>null</c>, gdy format jest nieznany.</summary>
    public static SortedDictionary<string, string>? Parse(byte[] content)
    {
        var entries = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in Encoding.UTF8.GetString(content).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = line.LastIndexOf('=');
            if (separator < 0)
            {
                return null;
            }

            entries[line[..separator]] = line[(separator + 1)..];
        }

        return entries;
    }

    [SuppressMessage("Security", "CA5350", Justification = "Format Scrivenera wymaga SHA-1; to suma kontrolna, nie zabezpieczenie.")]
    public static string Sha1(byte[] content) => Convert.ToHexStringLower(SHA1.HashData(content));
}
