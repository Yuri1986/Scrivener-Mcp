using System.IO.Abstractions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Rtf.Abstractions;

namespace Scrivener.Core.Project.Services;

public sealed class ProjectLoader : IProjectLoader
{
    private readonly IScrivxParser _scrivx;
    private readonly ISnapshotIndexParser _snapshots;
    private readonly IRtfDocumentReader _rtf;
    private readonly ICommentsParser _comments;
    private readonly IXmlLoader _xml;
    private readonly ISharedFileReader _files;
    private readonly IPause _pause;
    private readonly IFileSystem _fileSystem;
    private readonly IProjectNames _names;
    private readonly IScrivenerIds _ids;

    public ProjectLoader(
        IScrivxParser scrivx, ISnapshotIndexParser snapshots, IRtfDocumentReader rtf, ICommentsParser comments, IXmlLoader xml,
        ISharedFileReader files, IPause pause, IFileSystem fileSystem, IProjectNames names, IScrivenerIds ids)
    {
        ArgumentNullException.ThrowIfNull(scrivx);
        ArgumentNullException.ThrowIfNull(snapshots);
        ArgumentNullException.ThrowIfNull(rtf);
        ArgumentNullException.ThrowIfNull(comments);
        ArgumentNullException.ThrowIfNull(xml);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(pause);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(ids);

        _scrivx = scrivx;
        _snapshots = snapshots;
        _rtf = rtf;
        _comments = comments;
        _xml = xml;
        _files = files;
        _pause = pause;
        _fileSystem = fileSystem;
        _names = names;
        _ids = ids;
    }

    public ScrivenerProject Open(string directory)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        if (!_fileSystem.Directory.Exists(full))
        {
            throw new ScrivenerException($"No such project: {full}");
        }

        // The binder of an older project still parses, so without this refusal every document would look empty.
        var files = Path.Combine(full, "Files");
        if (_fileSystem.Directory.Exists(Path.Combine(files, "Docs")) && !_fileSystem.Directory.Exists(Path.Combine(files, "Data")))
        {
            throw new ScrivenerException(
                "The project uses a format older than Scrivener 3 (text in Files/Docs instead of Files/Data), which this server cannot read. " +
                "Make a copy of the project, open it in Scrivener 3, accept the conversion and close it.");
        }

        var expected = Path.Combine(full, Path.GetFileNameWithoutExtension(full) + ".scrivx");
        var candidates = _fileSystem.File.Exists(expected) ? [expected] : _fileSystem.Directory.GetFiles(full, "*.scrivx");
        return candidates.Length != 1
            ? throw new ScrivenerException($"The folder {full} should contain one .scrivx file, but it has {candidates.Length}.")
            : Create(full, candidates[0]);
    }

    /// <summary>The project and the parts that read its files; they live as long as the project is open.</summary>
    private ScrivenerProject Create(string directory, string scrivxPath)
    {
        var files = new ProjectFiles(_files, _pause, _fileSystem);
        var snapshots = new ProjectSnapshots(directory, files, _snapshots, _rtf, _ids, _fileSystem);
        return new ScrivenerProject(directory, scrivxPath, files, snapshots, _scrivx, _rtf, _comments, _xml, _names, _ids);
    }
}