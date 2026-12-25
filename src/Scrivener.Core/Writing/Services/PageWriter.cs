using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

public sealed class PageWriter : IPageWriter
{
    private static readonly string[] PageTemplates = ["content.rtf"];

    private readonly IEditPlans _plans;
    private readonly IEditText _text;
    private readonly TimeProvider _clock;
    private readonly IRtfWriter _rtfWriter;
    private readonly IMarkdownMerge _merge;

    public PageWriter(IEditPlans plans, IEditText text, TimeProvider clock, IRtfWriter rtfWriter, IMarkdownMerge merge)
    {
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(rtfWriter);
        ArgumentNullException.ThrowIfNull(merge);

        _plans = plans;
        _text = text;
        _clock = clock;
        _rtfWriter = rtfWriter;
        _merge = merge;
    }

    /// <summary>Adds a document and the missing folders above it. Returns the titles of the created folders.</summary>
    public List<string> AddPage(
        ScrivenerProject project, ChangePlan plan, string rootTitle, BinderItem? folder, string? newFolder, string id, string name, string body,
        Action<ScrivxEditor> edit, Func<string, RtfImage?>? images = null)
    {
        var scrivx = Path.GetFileName(project.ScrivxPath);
        var editor = _plans.Binder(plan, scrivx);
        var now = _clock.GetLocalNow();
        List<string> created = [];
        var parentId = folder?.Id ?? AddFolder(null, rootTitle);
        if (newFolder is not null)
        {
            parentId = AddFolder(parentId, newFolder);
        }

        editor.AddItem(parentId, id, BinderItemTypes.Text, name, now);
        edit(editor);
        editor.Touch(id, now);
        plan.Write(scrivx, editor.ToBytes());
        if (body.Length > 0)
        {
            WritePage(project, plan, id, body, Template(project, plan), images);
        }

        return created;

        string AddFolder(string? under, string folderTitle)
        {
            var folderId = NewId();
            editor.AddItem(under, folderId, BinderItemTypes.Folder, folderTitle, now);
            created.Add(folderTitle);
            return folderId;
        }
    }

    public void WritePage(ScrivenerProject project, ChangePlan plan, string id, string content, byte[]? headerSource, Func<string, RtfImage?>? images = null)
    {
        var written = _rtfWriter.FromMarkdown(content, headerSource, project.Styles, images);
        plan.Write($"Files/Data/{id}/content.rtf", written.Rtf);
        plan.Write($"Files/Data/{id}/content.styles", written.Styles);
    }

    /// <summary>Place of a new document in the server's folder. Refuses when the title already exists there.</summary>
    public PagePlace Place(ScrivenerProject project, string rootTitle, string? reference, string name)
    {
        var root = project.Roots.FirstOrDefault(r => r.Type == BinderItemTypes.Folder && r.Title == rootTitle);
        var (folder, newFolder) = Find();
        return newFolder is null && folder?.Children.FirstOrDefault(c => _text.Same(c.Title, name)) is { } existing
            ? throw new ScrivenerException($"The folder “{folder.Path}” already has “{existing.Title}” ({existing.Id}). Change the existing document or choose another title or subfolder.")
            : new PagePlace(folder, newFolder);

        (BinderItem? Folder, string? NewFolder) Find()
        {
            if (string.IsNullOrWhiteSpace(reference))
            {
                return (root, null);
            }

            var key = reference.Trim().Trim('/');
            List<BinderItem> matches = [.. (root?.SelfAndDescendants() ?? [])
                .Where(i => _text.Same(i.Id, key) || _text.Same(i.Title, key) || _text.Same(i.Path, key) || _text.Same(i.Path, $"{rootTitle}/{key}"))];
            return matches.Count switch
            {
                1 => (matches[0], null),
                0 when key.Contains('/', StringComparison.Ordinal) || Guid.TryParse(key, out _) => throw new ScrivenerException(
                    $"The folder “{rootTitle}” has no “{reference}”. Documents are created only in that folder. Give the title of a new subfolder without a slash."),
                0 => (root, _text.Title(key, "parent")),
                _ => throw new ScrivenerException(
                    $"“{reference}” matches {matches.Count} items. Give a UUID:\n" + string.Join('\n', matches.Select(m => $"- {m.Id}  {m.Path}"))),
            };
        }
    }

    public string PathOf(string rootTitle, BinderItem? folder, string? newFolder, string name) =>
        string.Join('/', new[] { folder?.Path ?? rootTitle, newFolder, name }.OfType<string>());

    public string NewId() => Guid.NewGuid().ToString("D").ToUpperInvariant();

    /// <summary>The Markdown the server will read from a document written from <paramref name="markdown"/>.</summary>
    public string Rendered(ScrivenerProject project, string markdown) => _merge.Render(markdown, project.Styles).ToMarkdown();

    public byte[]? Template(ScrivenerProject project, ChangePlan plan) => _plans.Template(project, plan, null, PageTemplates);
}