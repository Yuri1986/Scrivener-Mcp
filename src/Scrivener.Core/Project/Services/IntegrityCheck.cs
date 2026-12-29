using System.IO.Abstractions;
using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Core.Writing.Abstractions;


namespace Scrivener.Core.Project.Services;

/// <summary>Project integrity scan. It changes and repairs nothing.</summary>
public sealed class IntegrityCheck : IIntegrityCheck
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, throwOnInvalidBytes: true);

    private readonly IRtfDocumentReader _rtf;
    private readonly ITextStatistics _statistics;
    private readonly IDocsChecksum _checksum;
    private readonly ISharedFileReader _files;

    private readonly IFileSystem _fileSystem;
    private readonly IScrivenerIds _ids;

    public IntegrityCheck(
        IRtfDocumentReader rtf, ITextStatistics statistics, IDocsChecksum checksum, ISharedFileReader files, IFileSystem fileSystem,
        IScrivenerIds ids)
    {
        ArgumentNullException.ThrowIfNull(rtf);
        ArgumentNullException.ThrowIfNull(statistics);
        ArgumentNullException.ThrowIfNull(checksum);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(ids);

        _rtf = rtf;
        _statistics = statistics;
        _checksum = checksum;
        _files = files;
        _fileSystem = fileSystem;
        _ids = ids;
    }

    public IReadOnlyList<IntegrityProblem> Run(ScrivenerProject project)
    {
        var problems = new List<IntegrityProblem>();
        var items = project.ItemsWithTrash().ToList();
        var known = items.Select(i => i.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var data = project.FullPath(DocumentFile.Root.TrimEnd('/'));
        var checksums = ReadChecksums(data, problems);

        CheckBinder(items, problems);
        TryRead(() => project.Styles, problems);
        foreach (var item in items.Where(i => _ids.IsValid(i.Id)).DistinctBy(i => i.Id, StringComparer.OrdinalIgnoreCase))
        {
            CheckDocument(project, item, data, problems);
        }

        CheckChecksums(items, data, checksums, problems);
        CheckOrphans(data, known, problems);
        CheckSnapshots(project, known, problems);
        return [.. problems.OrderBy(p => p.Severity)];
    }

    private void CheckBinder(List<BinderItem> items, List<IntegrityProblem> problems)
    {
        foreach (var item in items.Where(i => !_ids.IsValid(i.Id)))
        {
            Error(problems, item.Id.Length == 0
                ? $"Item “{item.Path}” has no UUID."
                : $"Item “{item.Path}” has an invalid UUID: “{item.Id}”.");
        }

        foreach (var group in items.Where(i => i.Id.Length > 0).GroupBy(i => i.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
        {
            Error(problems, $"UUID {group.Key} is used by {group.Count()} binder items, so they share one content: " +
                string.Join(", ", group.Select(i => $"“{i.Path}”")) + ".");
        }

        // The protection of the manuscript depends on the folder type.
        var drafts = items.Count(i => i.Type == BinderItemTypes.Draft);
        if (drafts != 1)
        {
            Error(problems, $"A project should have one manuscript folder (DraftFolder), but this one has {drafts}.");
        }
    }

    private void CheckDocument(ScrivenerProject project, BinderItem item, string data, List<IntegrityProblem> problems)
    {
        var directory = Path.Combine(data, item.Id);
        if (!_fileSystem.Directory.Exists(directory))
        {
            // Main folders have no data directory.
            if (item.Parent is not null)
            {
                Warning(problems, $"{Name(item)} has no data directory. An empty document should have an empty directory; git and some backup programs lose these.");
            }

            return;
        }

        TryRead(() => project.ReadContent(item), problems);
        TryRead(() => project.ReadComments(item), problems);
        TryRead(() => project.ReadNotes(item), problems);
        var synopsis = Path.Combine(directory, "synopsis.txt");
        if (_fileSystem.File.Exists(synopsis))
        {
            try
            {
                StrictUtf8.GetString(_files.ReadAllBytes(synopsis));
            }
            catch (Exception e) when (e is DecoderFallbackException or IOException or UnauthorizedAccessException)
            {
                Error(problems, $"{Name(item)}: the synopsis is unreadable. {e.Message}");
            }
        }
    }

    /// <summary>The docs.checksum file is the only trace of files that should exist but are gone.</summary>
    private void CheckChecksums(
        List<BinderItem> items, string data, SortedDictionary<string, string> checksums, List<IntegrityProblem> problems)
    {
        var byId = items.ToLookup(i => i.Id, StringComparer.OrdinalIgnoreCase);
        foreach (var (key, expected) in checksums)
        {
            var parts = key.Split('/');
            if (parts.Length != 2 || !_ids.IsValid(parts[0]) || Path.GetFileName(parts[1]) != parts[1])
            {
                Warning(problems, $"Unknown entry in docs.checksum: {key}.");
                continue;
            }

            // The directory check covers files of items that are not in the binder.
            if (byId[parts[0]].FirstOrDefault() is not { } item)
            {
                continue;
            }

            var path = Path.Combine(data, parts[0], parts[1]);
            try
            {
                if (!_fileSystem.File.Exists(path))
                {
                    Error(problems, $"{Name(item)}: the file {parts[1]} is missing, although Scrivener saved it.");
                }
                else if (!string.Equals(_checksum.Sha1(_files.ReadAllBytes(path)), expected, StringComparison.OrdinalIgnoreCase))
                {
                    Warning(problems, $"{Name(item)}: the checksum of {parts[1]} differs from the one in docs.checksum. Another program or a sync changed it.");
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Error(problems, $"{Name(item)}: could not read the file {parts[1]}. {e.Message}");
            }
        }
    }

    private SortedDictionary<string, string> ReadChecksums(string data, List<IntegrityProblem> problems)
    {
        var path = Path.Combine(data, "docs.checksum");
        try
        {
            if (_fileSystem.File.Exists(path) && _checksum.Parse(_files.ReadAllBytes(path)) is { } entries)
            {
                return entries;
            }

            Warning(problems, "There is no readable docs.checksum file, so it is unknown whether any document files are lost.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Warning(problems, $"Could not read docs.checksum. {e.Message}");
        }

        return [];
    }

    private void CheckOrphans(string data, HashSet<string> known, List<IntegrityProblem> problems)
    {
        if (!_fileSystem.Directory.Exists(data))
        {
            Error(problems, "The Files/Data directory with the document content is missing.");
            return;
        }

        foreach (var directory in _fileSystem.Directory.EnumerateDirectories(data).Order(StringComparer.OrdinalIgnoreCase))
        {
            var name = Path.GetFileName(directory);
            if (known.Contains(name))
            {
                continue;
            }

            var files = _fileSystem.Directory.EnumerateFiles(directory).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal).ToList();
            Warning(problems, $"Orphaned directory Files/Data/{name}: the binder has no such item. " +
                (files.Count == 0 ? "It is empty." : $"Files: {string.Join(", ", files)}.") + Beginning(Path.Combine(directory, "content.rtf")));
        }
    }

    /// <summary>Beginning of an orphaned text, so that the author can tell what it was.</summary>
    private string Beginning(string path)
    {
        try
        {
            if (_fileSystem.File.Exists(path) && _rtf.Read(_files.ReadAllBytes(path)).PlainText is { Length: > 0 } text)
            {
                var start = _statistics.Sentences(text).First();
                return $" The content ({_statistics.CountWords(text)} words) begins with: “{(start.Length > 120 ? start[..120] + "…" : start)}”";
            }

            return "";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return " The content is unreadable.";
        }
    }

    private static void CheckSnapshots(ScrivenerProject project, HashSet<string> known, List<IntegrityProblem> problems)
    {
        foreach (var id in project.Snapshots.DocumentIds())
        {
            TryRead(() =>
            {
                var snapshots = project.Snapshots.Of(id);
                if (!known.Contains(id))
                {
                    Warning(problems, $"Orphaned snapshots ({snapshots.Count}) of document {id}, which is not in the binder.");
                }

                foreach (var snapshot in snapshots)
                {
                    if (snapshot.Title is null)
                    {
                        Warning(problems, $"Snapshot {snapshot.Id} has no entry in index.xml, so Scrivener may not show it.");
                    }

                    TryRead(() => project.Snapshots.Read(snapshot), problems);
                }

                return snapshots;
            }, problems);
        }
    }

    private static void TryRead(Func<object> read, List<IntegrityProblem> problems)
    {
        try
        {
            read();
        }
        catch (Exception e) when (e is ScrivenerException or IOException or UnauthorizedAccessException)
        {
            // Several documents may need the same unreadable file, e.g. styles.xml; it is reported once.
            if (!problems.Exists(p => p.Message == e.Message))
            {
                Error(problems, e.Message);
            }
        }
    }

    private static string Name(BinderItem item) => $"“{item.Path}” ({item.Id})";

    private static void Error(List<IntegrityProblem> problems, string message) => problems.Add(new(ProblemSeverity.Error, message));

    private static void Warning(List<IntegrityProblem> problems, string message) => problems.Add(new(ProblemSeverity.Warning, message));
}