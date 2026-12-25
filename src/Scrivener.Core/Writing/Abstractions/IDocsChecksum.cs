using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Abstractions;

/// <summary>The <c>Files/Data/docs.checksum</c> file: sorted <c>UUID/file=sha1</c> lines (docs/FORMAT.md, 6).</summary>
public interface IDocsChecksum
{
    byte[] Update(byte[] current, IEnumerable<FileChange> changes);

    SortedDictionary<string, string>? Parse(byte[] content);

    string Sha1(byte[] content);
}