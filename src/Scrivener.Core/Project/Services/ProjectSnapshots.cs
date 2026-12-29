using System.IO.Abstractions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Rtf.Models;

namespace Scrivener.Core.Project.Services;

/// <summary>The snapshots of one open project: the versions of documents that the author saved in Scrivener.</summary>
public sealed class ProjectSnapshots
{
    private const string Suffix = ".snapshots";

    private readonly string _directory;
    private readonly ProjectFiles _files;
    private readonly ISnapshotIndexParser _index;
    private readonly IRtfDocumentReader _rtf;
    private readonly IScrivenerIds _ids;
    private readonly IFileSystem _fileSystem;

    /// <param name="projectDirectory">The <c>.scriv</c> folder.</param>
    /// <param name="files">The files of the project.</param>
    /// <param name="index">Parser of a snapshot index.</param>
    /// <param name="rtf">Reader of a snapshot's content.</param>
    /// <param name="ids">The identifier comes from a file and becomes a directory name, so it has to prove to be one.</param>
    /// <param name="fileSystem">The file system the project lies in.</param>
    internal ProjectSnapshots(
        string projectDirectory, ProjectFiles files, ISnapshotIndexParser index, IRtfDocumentReader rtf, IScrivenerIds ids, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(projectDirectory);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(index);
        ArgumentNullException.ThrowIfNull(rtf);
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _directory = Path.Combine(projectDirectory, "Snapshots");
        _files = files;
        _index = index;
        _rtf = rtf;
        _ids = ids;
        _fileSystem = fileSystem;
    }

    /// <summary>UUIDs of documents that have a snapshot directory, including those removed from the binder.</summary>
    public IReadOnlyList<string> DocumentIds() => _fileSystem.Directory.Exists(_directory)
        ? [.. _fileSystem.Directory.EnumerateDirectories(_directory, "*" + Suffix)
            .Select(d => Path.GetFileName(d)[..^Suffix.Length]).Where(_ids.IsValid).Order(StringComparer.OrdinalIgnoreCase)]
        : [];

    /// <summary>Snapshots of a document from the oldest: index entries and files without an entry.</summary>
    public IReadOnlyList<DocumentSnapshot> Of(string documentId)
    {
        if (!_ids.IsValid(documentId) || !_fileSystem.Directory.Exists(DirectoryOf(documentId)))
        {
            return [];
        }

        var stamps = _fileSystem.Directory.EnumerateFiles(DirectoryOf(documentId), "*.rtf")
            .Select(f => Path.GetFileNameWithoutExtension(f)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var entries = Entries(documentId);
        return [.. entries.Select(e => new DocumentSnapshot(documentId, e.Stamp, e.Title, stamps.Contains(e.Stamp)))
            .Concat(stamps.Except(entries.Select(e => e.Stamp), StringComparer.OrdinalIgnoreCase)
                .Select(s => new DocumentSnapshot(documentId, s, null, true)))
            .OrderBy(s => s.Stamp, StringComparer.Ordinal)];
    }

    /// <summary>Finds a snapshot by the identifier from <see cref="DocumentSnapshot.Id"/>.</summary>
    public DocumentSnapshot Find(string snapshotId)
    {
        ArgumentNullException.ThrowIfNull(snapshotId);

        var id = snapshotId.Trim();
        return Of(id.Split('/')[0]).FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase))
            ?? throw new ScrivenerException($"Snapshot “{snapshotId}” not found. Use {ToolNames.ListSnapshots} to see the identifiers.");
    }

    public RtfDocument Read(DocumentSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        return _files.Read(Path.Combine(DirectoryOf(snapshot.DocumentId), snapshot.Stamp + ".rtf"), b => _rtf.Read(b), $"snapshot {snapshot.Id}")
            ?? throw new ScrivenerException($"Snapshot {snapshot.Id} has an entry in the index, but its content file is missing.");
    }

    public IReadOnlyDictionary<string, DocumentComment> ReadComments(DocumentSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        return Entries(snapshot.DocumentId).FirstOrDefault(e => e.Stamp == snapshot.Stamp)?.Comments ?? new Dictionary<string, DocumentComment>();
    }

    private string DirectoryOf(string documentId) => Path.Combine(_directory, documentId + Suffix);

    private SnapshotEntry[] Entries(string documentId) =>
        _files.Read(Path.Combine(DirectoryOf(documentId), "index.xml"), _index.Parse, $"snapshot index of document {documentId}") ?? [];
}