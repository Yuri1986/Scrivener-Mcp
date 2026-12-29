using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Project.Abstractions;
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
    private readonly IEditPlans _plans;
    private readonly IEditText _text;
    private readonly TimeProvider _clock;
    private readonly IRtfWriter _rtfWriter;
    private readonly IMarkdownMerge _merge;
    private readonly IProjectNames _names;
    private readonly IScrivenerIds _ids;
    private readonly RtfTemplates _templates;

    public PageWriter(
        IEditPlans plans, IEditText text, TimeProvider clock, IRtfWriter rtfWriter, IMarkdownMerge merge, IProjectNames names, IScrivenerIds ids,
        RtfTemplates templates)
    {
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(rtfWriter);
        ArgumentNullException.ThrowIfNull(merge);
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(templates);

        _plans = plans;
        _text = text;
        _clock = clock;
        _rtfWriter = rtfWriter;
        _merge = merge;
        _names = names;
        _ids = ids;
        _templates = templates;
    }

    public List<string> AddPage(ScrivenerProject project, ChangePlan plan, NewPage page, Action<ScrivxEditor> edit)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(edit);

        var now = _clock.GetLocalNow();
        List<string> created = [];
        _plans.EditBinder(project, plan, page.Id, now, editor =>
        {
            var parentId = page.Place.Folder?.Id ?? AddFolder(editor, null, page.RootTitle);
            if (page.Place.NewFolder is { } newFolder)
            {
                parentId = AddFolder(editor, parentId, newFolder);
            }

            editor.AddItem(parentId, page.Id, BinderItemTypes.Text, page.Name, now);
            edit(editor);
        });
        if (page.Body.Length > 0)
        {
            WritePage(project, plan, page.Id, page.Body, page.Images);
        }

        return created;

        string AddFolder(ScrivxEditor editor, string? under, string folderTitle)
        {
            var folderId = _ids.Create();
            editor.AddItem(under, folderId, BinderItemTypes.Folder, folderTitle, now);
            created.Add(folderTitle);
            return folderId;
        }
    }

    public void WritePage(ScrivenerProject project, ChangePlan plan, string id, string content, Func<string, RtfImage?>? images = null)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(plan);

        var file = new DocumentFile(id, "content.rtf").Path;
        var written = _rtfWriter.FromMarkdown(content, plan.Read(file) ?? _templates.ForPage(project, plan), project.Styles, images);
        plan.Write(file, written.Rtf);
        plan.Write(new DocumentFile(id, "content.styles").Path, written.Styles);
    }

    /// <summary>Place of a new document in the server's folder. Refuses when the title already exists there.</summary>
    public PagePlace Place(ScrivenerProject project, string rootTitle, string? reference, string name)
    {
        var root = project.Roots.FirstOrDefault(r => r.IsInFolder(rootTitle));
        var (folder, newFolder) = Find();
        return newFolder is null && folder?.Children.FirstOrDefault(c => _names.Same(c.Title, name)) is { } existing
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
                .Where(i => _names.Same(i.Id, key) || _names.Same(i.Title, key) || _names.Same(i.Path, key) || _names.Same(i.Path, $"{rootTitle}/{key}"))];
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

    /// <summary>The Markdown the server will read from a document written from <paramref name="markdown"/>.</summary>
    public string Rendered(ScrivenerProject project, string markdown) => _merge.Render(markdown, project.Styles).ToMarkdown();
}