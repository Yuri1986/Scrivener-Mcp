using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Services;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

/// <summary>The project's side of the exchange with the wiki: documents made from articles and their links. Each change goes through <see cref="ProjectWriter"/>.</summary>
public sealed class ArticleEditor
{
    private readonly ServerOptions _options;
    private readonly TimeProvider _clock;
    private readonly IEditPlans _plans;
    private readonly IPageWriter _pages;
    private readonly IEditText _text;
    private readonly IMarkdownMerge _merge;
    private readonly IPolishMarkers _markers;
    private readonly ChangeHistory _history;
    private readonly IArticleStates _states;

    public ArticleEditor(ServerOptions options, TimeProvider clock, IEditPlans plans, IPageWriter pages, IEditText text, IMarkdownMerge merge, IPolishMarkers markers, ChangeHistory history, IArticleStates states)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(merge);
        ArgumentNullException.ThrowIfNull(markers);
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(states);

        _options = options;
        _clock = clock;
        _plans = plans;
        _pages = pages;
        _text = text;
        _merge = merge;
        _markers = markers;
        _history = history;
        _states = states;
    }

    /// <summary>Creates a document from an article in the wiki folder and writes the link on both sides.</summary>
    public PageResult ImportArticle(ScrivenerProject project, ArticleImport article)
    {
        var name = _text.Title(article.Title, "title");
        var body = _text.Lines(article.Body).Trim('\n');
        var shown = _text.Lines(article.Shown).Trim('\n');
        var synopsis = _text.Lines(article.Summary).Trim();
        var names = article.Tags.Count == 0 ? [] : _text.Names(article.Tags);
        _text.VerifyCharacters(synopsis);
        names.ForEach(n => _text.VerifyCharacters(n));
        var (folder, newFolder) = _pages.Place(project, _options.WikiFolderTitle, article.Parent, name);
        var path = _pages.PathOf(_options.WikiFolderTitle, folder, newFolder, name);
        var known = project.Definitions.Keywords;
        List<string> keywords = [.. names.Select(n => known.FirstOrDefault(k => _text.Same(k.Title, n))?.Title ?? n)];
        List<string> created = [];
        var state = new WikiState(article.WikiPath, article.Base, _pages.Rendered(project, shown), synopsis, keywords, name);
        var request = new ChangeRequest(ToolNames.ImportFromWiki, WriteOperation.ImportFromWiki, article.DocumentId, path, "wiki article", "", body, state);
        var entry = _plans.Write(project, request, plan =>
        {
            created = _pages.AddPage(project, plan, _options.WikiFolderTitle, folder, newFolder, article.DocumentId, name, shown, editor =>
            {
                editor.SetKeywords(article.DocumentId, [.. keywords.Select(k => known.FirstOrDefault(d => d.Title == k)?.Id ?? editor.AddKeywordDefinition(k))]);
                SetWikiPath(project, editor, article.DocumentId, article.WikiPath);
            }, article.Images);
            if (synopsis.Length > 0)
            {
                plan.Write($"Files/Data/{article.DocumentId}/synopsis.txt", Encoding.UTF8.GetBytes(synopsis));
            }

            WriteFile(plan, article.WikiPath, article.File);
        });
        return new PageResult(article.DocumentId, path, entry, created) { CreatedKeywords = [.. names.Where(n => !known.Any(k => _text.Same(k.Title, n)))] };
    }

    /// <summary>Writes a new wiki article made from a document, and the link in the project.</summary>
    public ChangeEntry? ExportArticle(ScrivenerProject project, BinderItem item, string wikiPath, ArticleFile file, string article)
    {
        var state = _states.Current(project, item, wikiPath, article);
        return EditLink(project, item, ToolNames.ExportToWiki, WriteOperation.ExportToWiki, wikiPath, wikiPath, file, state);
    }

    /// <summary>Removes the link to the wiki. The content stays on both sides.</summary>
    /// <param name="project">Project.</param>
    /// <param name="item">Linked document.</param>
    /// <param name="wikiPath">Article path.</param>
    /// <param name="file">Article without the link; <c>null</c> = do not change it.</param>
    public ChangeEntry? Unlink(ScrivenerProject project, BinderItem item, string wikiPath, ArticleFile? file) =>
        EditLink(project, item, ToolNames.Unlink, WriteOperation.UnlinkFromWiki, null, wikiPath, file, null);

    /// <summary>Whether writing the article again would improve the look of the document, e.g. because new link targets have appeared.</summary>
    public bool IsOutdated(ScrivenerProject project, BinderItem item, string shown)
    {
        var root = item;
        while (root.Parent is { } parent)
        {
            root = parent;
        }

        // There is no point in offering a pull that would be refused anyway.
        return root.Type == BinderItemTypes.Folder && root.Title == _options.WikiFolderTitle && project.ReadComments(item).Count == 0
            && project.ReadContent(item) is var now && _merge.Render(_text.Lines(shown).Trim('\n'), project.Styles) is var better
            // Fewer images mean that their files are gone from the wiki, and a refresh would remove them from the document too.
            && better.ImageCount >= now.ImageCount && Look(now) != Look(better);

        (string, int) Look(RtfDocument document) => (_markers.ToEnglish(document.ToMarkdown()), document.Paragraphs.Count(p => p.Text.Length > 0 && (p.IsCode || p.IsRow || p.Runs.Any(r => r.Style.Code || r.Style.Strikethrough || r.Style.Highlight))));
    }

    public WikiState? LastExchange(ScrivenerProject project, BinderItem item) => _history.LastExchange(project, item.Id);

    public IEnumerable<WikiState> Exchanges(ScrivenerProject project, BinderItem item) => _history.Exchanges(project, item.Id);

    /// <summary>Replaces the content, synopsis and keywords of a document with those of the article. The server does not change the title.</summary>
    public PageResult PullArticle(ScrivenerProject project, BinderItem item, ArticleContent article) =>
        WriteArticle(project, item, article, ToolNames.PullFromWiki, WriteOperation.PullFromWiki);

    /// <summary>Writes one common version to both sides, after the author has chosen a side for each difference.</summary>
    public PageResult ResolveArticle(ScrivenerProject project, BinderItem item, ArticleContent article) =>
        WriteArticle(project, item, article, ToolNames.ResolveDifferences, WriteOperation.ResolveDifferences);

    private PageResult WriteArticle(ScrivenerProject project, BinderItem item, ArticleContent article, string tool, WriteOperation operation)
    {
        if (project.ReadComments(item).Count > 0)
        {
            throw new ScrivenerException($"Document “{item.Title}” has comments or footnotes, and replacing the content would remove them.");
        }

        var state = _states.From(project, item.Title, article);
        var body = _text.Lines(article.Body).Trim('\n');
        var shown = _text.Lines(article.Shown).Trim('\n');
        _text.VerifyCharacters(state.Synopsis);
        var known = project.Definitions.Keywords;
        List<string> created = [.. state.Keywords.Where(n => !known.Any(k => k.Title == n))];
        created.ForEach(n => _text.VerifyCharacters(n));
        var before = project.ReadContent(item).ToMarkdown();
        var request = new ChangeRequest(tool, operation, item.Id, item.Path, "wiki article", before, body, state);
        var entry = _plans.Write(project, request, plan =>
        {
            var scrivx = Path.GetFileName(project.ScrivxPath);
            var editor = _plans.Binder(plan, scrivx);
            editor.SetKeywords(item.Id, [.. state.Keywords.Select(k => known.FirstOrDefault(d => d.Title == k)?.Id ?? editor.AddKeywordDefinition(k))]);
            editor.Touch(item.Id, _clock.GetLocalNow());
            plan.Write(scrivx, editor.ToBytes());
            var content = plan.Read(item.DataFile("content.rtf"));
            if (body.Length > 0 || content is not null)
            {
                _pages.WritePage(project, plan, item.Id, shown, content ?? _pages.Template(project, plan), article.Images);
            }

            if (state.Synopsis != project.ReadSynopsis(item))
            {
                plan.Write(item.DataFile("synopsis.txt"), state.Synopsis.Length == 0 ? null : Encoding.UTF8.GetBytes(state.Synopsis));
            }

            WriteFile(plan, article.WikiPath, article.File);
        });
        return new PageResult(item.Id, item.Path, entry, []) { CreatedKeywords = created };
    }

    /// <summary>Writes changes from a document to an existing article. The project does not change.</summary>
    public ChangeEntry? PushArticle(ScrivenerProject project, BinderItem item, string wikiPath, string before, string after, ArticleFile file) => _plans.Write(
        project,
        new ChangeRequest(ToolNames.PushToWiki, WriteOperation.PushToWiki, item.Id, item.Path, "wiki article", before, after, _states.Current(project, item, wikiPath, after)),
        plan => WriteFile(plan, wikiPath, file));

    private ChangeEntry? EditLink(
        ScrivenerProject project, BinderItem item, string tool, WriteOperation operation, string? link, string wikiPath, ArticleFile? file, WikiState? state)
    {
        var request = new ChangeRequest(
            tool, operation, item.Id, item.Path, "wiki link", project.Definitions.WikiPath(item) ?? "", link ?? "", state);
        return _plans.Write(project, request, plan =>
        {
            var scrivx = Path.GetFileName(project.ScrivxPath);
            var editor = _plans.Binder(plan, scrivx);
            SetWikiPath(project, editor, item.Id, link);
            editor.Touch(item.Id, _clock.GetLocalNow());
            plan.Write(scrivx, editor.ToBytes());
            if (file is not null)
            {
                WriteFile(plan, wikiPath, file);
            }
        });
    }

    /// <summary>The wiki is the author's, and they may save an article at any moment: what the server writes was made from what it read, so that has to be still there.</summary>
    private static void WriteFile(ChangePlan plan, string wikiPath, ArticleFile file)
    {
        var path = WikiPaths.Prefix + wikiPath;
        var now = plan.Read(path);
        var unchanged = now is null ? file.Read is null : file.Read is not null && now.AsSpan().SequenceEqual(file.Read);
        if (!unchanged)
        {
            throw new ScrivenerException($"The article {wikiPath} was saved in the wiki while the server was working on it. Nothing was written. Call the tool again.");
        }

        plan.Write(path, file.Written);
    }

    private static void SetWikiPath(ScrivenerProject project, ScrivxEditor editor, string id, string? path)
    {
        var field = project.Definitions.CustomFields.FirstOrDefault(f => f.Title == ProjectDefinitions.WikiPathTitle);
        if (field is not null and not { Type: "Text" })
        {
            throw new ScrivenerException($"The custom field “{field.Title}” has the type {field.Type}, but a wiki link requires a text field.");
        }

        editor.SetCustomMetadata(id, field?.Id ?? editor.AddTextField(ProjectDefinitions.WikiPathTitle), path);
    }
}