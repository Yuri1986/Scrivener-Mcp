using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

/// <summary>The <c>Files/Data/docs.checksum</c> file: sorted <c>UUID/file=sha1</c> lines (docs/FORMAT.md, 6).</summary>
public sealed class DocsChecksum : IDocsChecksum
{
    public const string Path = DocumentFile.Root + "docs.checksum";

    public byte[] Update(byte[] current, IEnumerable<FileChange> changes)
    {
        var entries = Parse(current) ?? throw new ScrivenerException("The docs.checksum file has an unknown format, so writing is on hold.");
        foreach (var change in changes.Where(c => c.Path.StartsWith(DocumentFile.Root, StringComparison.Ordinal)
            // Scrivener does not include this file in the checksums.
            && !c.Path.EndsWith("/content.styles", StringComparison.Ordinal)))
        {
            var key = change.Path[DocumentFile.Root.Length..];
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

    /// <summary><c>UUID/file</c> → SHA-1 entries; <c>null</c> when the format is unknown.</summary>
    public SortedDictionary<string, string>? Parse(byte[] content)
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

    [SuppressMessage("Security", "CA5350", Justification = "Scrivener's format requires SHA-1; it is a checksum, not a security measure.")]
    public string Sha1(byte[] content) => Convert.ToHexStringLower(SHA1.HashData(content));
}