using System.Globalization;
using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Abstractions;

namespace Scrivener.Core.Project.Services;

public sealed class SnapshotTexts : ISnapshotTexts
{
    private readonly ITextStatistics _statistics;
    private readonly ITextDiff _diff;

    public SnapshotTexts(ITextStatistics statistics, ITextDiff diff)
    {
        ArgumentNullException.ThrowIfNull(statistics);
        ArgumentNullException.ThrowIfNull(diff);

        _statistics = statistics;
        _diff = diff;
    }

    public string List(ScrivenerProject project, string? document)
    {
        ArgumentNullException.ThrowIfNull(project);

        var text = new StringBuilder();
        var count = 0;
        foreach (var id in string.IsNullOrWhiteSpace(document) ? project.Snapshots.DocumentIds() : [project.Find(document).Id])
        {
            text.Append(CultureInfo.InvariantCulture, $"\n## {project.FindById(id)?.Path ?? "(the document is no longer in the binder)"}\n");
            try
            {
                foreach (var snapshot in project.Snapshots.Of(id))
                {
                    count++;
                    text.Append(CultureInfo.InvariantCulture, $"- `{snapshot.Id}` {snapshot.Title ?? "(no entry in the index)"} — ")
                        .Append(snapshot.HasFile
                            ? $"{_statistics.CountWords(project.Snapshots.Read(snapshot).PlainText)} words\n"
                            : "the content file is missing\n");
                }
            }
            catch (ScrivenerException e)
            {
                // One damaged file must not hide the snapshots of other documents.
                text.Append("- ").Append(e.Message).Append('\n');
            }
        }

        return text.Insert(0, $"Snapshots: {count}\n").ToString();
    }

    public string Read(ScrivenerProject project, string snapshotId)
    {
        ArgumentNullException.ThrowIfNull(project);

        var snapshot = project.Snapshots.Find(snapshotId);
        var content = project.Snapshots.Read(snapshot).ToMarkdown(project.Snapshots.ReadComments(snapshot));
        return $"# {snapshot.Title ?? snapshot.Stamp}\n\n{content}";
    }

    public string Compare(ScrivenerProject project, string snapshotId)
    {
        ArgumentNullException.ThrowIfNull(project);

        var snapshot = project.Snapshots.Find(snapshotId);
        var item = project.FindById(snapshot.DocumentId) ?? throw new ScrivenerException(
            $"The document of this snapshot is no longer in the binder, so there is nothing to compare with. Use {ToolNames.ReadSnapshot} to see the content.");
        var before = project.Snapshots.Read(snapshot);
        var after = project.ReadContent(item);
        var difference = _diff.Render(
            WithComments(before, project.Snapshots.ReadComments(snapshot)), WithComments(after, project.ReadComments(item)));
        return $"# {item.Path}\n\nSnapshot “{snapshot.Title ?? snapshot.Stamp}” → current version. " +
            $"Words: {_statistics.CountWords(before.PlainText)} → {_statistics.CountWords(after.PlainText)}.\n\n" +
            (difference.Length > 0 ? difference : "The text is identical. Formatting was not compared.");
    }

    private static string WithComments(RtfDocument content, IReadOnlyDictionary<string, DocumentComment> comments) => string.Join(
        '\n', comments.Values.Select(c => $"[{(c.IsFootnote ? "footnote" : "comment")}] {c.Text}").Prepend(content.PlainText));
}
