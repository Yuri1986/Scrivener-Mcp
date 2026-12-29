using System.IO.Abstractions;

using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

/// <summary>
/// Changes of one operation, prepared in memory. It reads the files it is asked about, and nothing reaches the disk until the plan passes
/// <see cref="WritePolicy"/>. <see cref="ProjectWriter"/> creates one for each operation.
/// </summary>
public sealed class ChangePlan
{
    private readonly Func<string, string> _locate;
    private readonly IDocsChecksum _checksum;
    private readonly ISharedFileReader _files;
    private readonly IFileSystem _fileSystem;
    private readonly Dictionary<string, byte[]?> _original = [];
    private readonly Dictionary<string, byte[]?> _planned = [];

    internal ChangePlan(Func<string, string> locate, IDocsChecksum checksum, ISharedFileReader files, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(locate);
        ArgumentNullException.ThrowIfNull(checksum);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _locate = locate;
        _checksum = checksum;
        _files = files;
        _fileSystem = fileSystem;
    }

    /// <summary>State of a file including the earlier changes in the plan.</summary>
    /// <param name="path">Path as in <see cref="FileChange"/>.</param>
    public byte[]? Read(string path)
    {
        if (_planned.TryGetValue(path, out var content))
        {
            return content;
        }

        var full = _locate(path);
        content = _fileSystem.File.Exists(full) ? _files.ReadAllBytes(full) : null;
        _original[path] = content;
        _planned[path] = content;
        return content;
    }

    /// <summary>Plans new file content; <c>null</c> deletes the file.</summary>
    public void Write(string path, byte[]? content)
    {
        Read(path);
        _planned[path] = content;
    }

    internal byte[]? Original(string path) => _original[path];

    /// <summary>Actual changes, with the <c>docs.checksum</c> update added. The .scrivx file comes last, because it points to the others.</summary>
    internal IReadOnlyList<FileChange> GetChanges()
    {
        var changes = Changed();
        if (changes.Any(c => c.Path.StartsWith(DocumentFile.Root, StringComparison.Ordinal)) && Read(DocsChecksum.Path) is { } checksums)
        {
            Write(DocsChecksum.Path, _checksum.Update(checksums, changes));
            changes = Changed();
        }

        return [.. changes.OrderBy(c => c.Path.EndsWith(".scrivx", StringComparison.OrdinalIgnoreCase))];

        List<FileChange> Changed() => [.. _planned.Select(p => new FileChange(p.Key, _original[p.Key], p.Value))
            .Where(c => !(c.Before is null ? c.After is null : c.After is not null && c.Before.AsSpan().SequenceEqual(c.After)))];
    }
}