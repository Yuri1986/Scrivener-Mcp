using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Text.Abstractions;

namespace Scrivener.Core.Project.Services;

public sealed class ProjectLoader : IProjectLoader
{
    private readonly ProjectParsers _parsers;

    public ProjectLoader(
        IScrivxParser scrivx, ISnapshotIndexParser snapshots, IRtfDocumentReader rtf, ICommentsParser comments, IXmlLoader xml, ITextStatistics statistics,
        ISharedFileReader files, IPause pause)
    {
        ArgumentNullException.ThrowIfNull(scrivx);
        ArgumentNullException.ThrowIfNull(snapshots);
        ArgumentNullException.ThrowIfNull(rtf);
        ArgumentNullException.ThrowIfNull(comments);
        ArgumentNullException.ThrowIfNull(xml);
        ArgumentNullException.ThrowIfNull(statistics);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(pause);

        _parsers = new ProjectParsers(scrivx, snapshots, rtf, comments, xml, statistics, files, pause);
    }

    public ScrivenerProject Open(string directory)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        if (!Directory.Exists(full))
        {
            throw new ScrivenerException($"No such project: {full}");
        }

        // The binder of an older project still parses, so without this refusal every document would look empty.
        var files = Path.Combine(full, "Files");
        if (Directory.Exists(Path.Combine(files, "Docs")) && !Directory.Exists(Path.Combine(files, "Data")))
        {
            throw new ScrivenerException(
                "The project uses a format older than Scrivener 3 (text in Files/Docs instead of Files/Data), which this server cannot read. " +
                "Make a copy of the project, open it in Scrivener 3, accept the conversion and close it.");
        }

        var expected = Path.Combine(full, Path.GetFileNameWithoutExtension(full) + ".scrivx");
        var candidates = File.Exists(expected) ? [expected] : Directory.GetFiles(full, "*.scrivx");
        return candidates.Length != 1
            ? throw new ScrivenerException($"The folder {full} should contain one .scrivx file, but it has {candidates.Length}.")
            : new ScrivenerProject(full, candidates[0], _parsers);
    }
}