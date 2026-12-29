using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

/// <summary>Creates and replaces the server's pages. Each change goes through <see cref="ProjectWriter"/>.</summary>
public sealed class PageEditor
{
    private readonly ServerOptions _options;
    private readonly TimeProvider _clock;
    private readonly IEditPlans _plans;
    private readonly IPageWriter _pages;
    private readonly IEditText _text;
    private readonly ChangeHistory _history;

    public PageEditor(ServerOptions options, TimeProvider clock, IEditPlans plans, IPageWriter pages, IEditText text, ChangeHistory history)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(history);

        _options = options;
        _clock = clock;
        _plans = plans;
        _pages = pages;
        _text = text;
        _history = history;
    }

    /// <summary>Creates a page in the server's folder. A missing folder is created with it.</summary>
    /// <param name="project">Project.</param>
    /// <param name="title">Page title.</param>
    /// <param name="content">Content in Markdown.</param>
    /// <param name="parent">UUID, title or path in the server's folder; an unknown title creates a subfolder.</param>
    public PageResult CreatePage(ScrivenerProject project, string title, string content, string? parent)
    {
        var name = _text.Title(title, "title");
        var body = _text.Content(content);
        var (folder, newFolder) = _pages.Place(project, _options.InboxFolderTitle, parent, name);
        var id = _pages.NewId();
        var path = _pages.PathOf(_options.InboxFolderTitle, folder, newFolder, name);
        List<string> created = [];
        var entry = _plans.Write(project, new ChangeRequest(ToolNames.CreatePage, WriteOperation.CreatePage, id, path, "content", "", body), plan =>
            created = _pages.AddPage(project, plan, _options.InboxFolderTitle, folder, newFolder, id, name, body, _ => { }));
        return new PageResult(id, path, entry, created);
    }

    /// <summary>Replaces the content of a page created by the server. Overwrites the author's changes only on explicit request.</summary>
    public PageResult UpdatePage(ScrivenerProject project, string document, string content, AuthorChanges changes)
    {
        var item = project.Find(document);
        var body = _text.Content(content);
        var comments = project.ReadComments(item);
        var before = project.ReadContent(item).ToMarkdown(comments);
        // WritePolicy recognizes a server page by this entry; here it serves to detect later changes by the author.
        if (_history.LastPageContent(project, item.Id) is { } last)
        {
            if (comments.Count > 0)
            {
                throw new ScrivenerException($"The page “{item.Title}” has comments or footnotes, and replacing the content would remove them. Create a new page.");
            }

            if (project.ReadContent(item).ImageCount > 0)
            {
                throw new ScrivenerException($"The page “{item.Title}” has images, and replacing the content would remove them. Create a new page.");
            }

            if (changes == AuthorChanges.Protect && _pages.Rendered(project, last) != before)
            {
                throw new ScrivenerException(
                    $"The page “{item.Title}” has changed since the server last wrote it, probably because the author edited it. " +
                    $"Read it with {ToolNames.ReadDocument} and take those changes into account. With the author's consent, use overwrite=true.");
            }

            if (_pages.Rendered(project, body) == before)
            {
                return new PageResult(item.Id, item.Path, null, []);
            }
        }

        var entry = _plans.Write(project, new ChangeRequest(ToolNames.UpdatePage, WriteOperation.UpdatePage, item.Id, item.Path, "content", before, body), plan =>
        {
            var scrivx = Path.GetFileName(project.ScrivxPath);
            var editor = _plans.Binder(plan, scrivx);
            editor.Touch(item.Id, _clock.GetLocalNow());
            plan.Write(scrivx, editor.ToBytes());
            _pages.WritePage(project, plan, item.Id, body, plan.Read(item.DataFile("content.rtf")) ?? _pages.Template(project, plan));
        });
        return new PageResult(item.Id, item.Path, entry, []);
    }
}