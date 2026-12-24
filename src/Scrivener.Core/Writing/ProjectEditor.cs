using System.Globalization;
using System.Text;
using System.Xml;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;
using Scrivener.Core.Model;
using Scrivener.Core.Project;
using Scrivener.Core.Rtf;
using Scrivener.Core.Text;

namespace Scrivener.Core.Writing;

/// <summary>Result of an operation. <see cref="Entry"/> is <c>null</c> when the project was already in the requested state.</summary>
public sealed record EditResult(string Document, string Field, string Before, string After, ChangeEntry? Entry, IReadOnlyList<string> CreatedKeywords);

/// <summary>Result of writing a page. <see cref="Entry"/> is <c>null</c> when the page already had this content.</summary>
public sealed record PageResult(string Id, string Document, ChangeEntry? Entry, IReadOnlyList<string> CreatedFolders)
{
    public IReadOnlyList<string> CreatedKeywords { get; init; } = [];
}

/// <summary>Wiki article to be written to its linked document.</summary>
/// <param name="WikiPath">Article path relative to the wiki directory.</param>
/// <param name="Body">Content in Markdown.</param>
/// <param name="Shown">Content in the form the document should show.</param>
/// <param name="Summary">Synopsis.</param>
/// <param name="Tags">Keywords; unknown ones are created in the project.</param>
/// <param name="Base">Article without the <c>scrivener:</c> block.</param>
/// <param name="Content">Article file with the link written in it.</param>
/// <param name="Images">Images that <paramref name="Shown"/> refers to.</param>
public sealed record ArticleContent(string WikiPath, string Body, string Shown, string Summary, IReadOnlyList<string> Tags, string Base, byte[] Content,
    Func<string, RtfImage?>? Images = null);

/// <summary>Wiki article to be created in the project.</summary>
/// <param name="DocumentId">UUID of the new document, already written in <paramref name="Content"/>.</param>
/// <param name="WikiPath">Article path relative to the wiki directory.</param>
/// <param name="Title">Document title.</param>
/// <param name="Body">Content in Markdown.</param>
/// <param name="Shown">Content in the form the document should show.</param>
/// <param name="Summary">Synopsis.</param>
/// <param name="Tags">Keywords; unknown ones are created in the project.</param>
/// <param name="Parent">Subfolder in the wiki folder.</param>
/// <param name="Base">Article without the <c>scrivener:</c> block.</param>
/// <param name="Content">Article file with the link written in it.</param>
/// <param name="Images">Images that <paramref name="Shown"/> refers to.</param>
public sealed record ArticleImport(
    string DocumentId, string WikiPath, string Title, string Body, string Shown, string Summary, IReadOnlyList<string> Tags, string? Parent, string Base, byte[] Content,
    Func<string, RtfImage?>? Images = null);

/// <summary>Changes to synopses, notes, metadata and the server's pages. Each goes through <see cref="ProjectWriter"/>.</summary>
public sealed class ProjectEditor(ProjectWriter writer, ServerOptions options, TimeProvider clock)
{
    private static readonly string[] NoteTemplates = ["notes.rtf", "content.rtf"];
    private static readonly string[] PageTemplates = ["content.rtf"];
    private static readonly string[] Yes = ["yes", "true", "1", "tak"]; // The author's prompts may be in Polish.
    private static readonly string[] No = ["no", "false", "0", "nie"];

    public EditResult SetSynopsis(ScrivenerProject project, string document, string text)
    {
        var item = Item(project, document);
        var value = Lines(text).Trim();
        return Apply(project, item, "set_synopsis", WriteOperation.SetSynopsis, "synopsis", project.ReadSynopsis(item), value,
            // Scrivener does not keep an empty synopsis in a file.
            plan => plan.Write(DataFile(item, "synopsis.txt"), value.Length == 0 ? null : Encoding.UTF8.GetBytes(value)));
    }

    public EditResult AppendNote(ScrivenerProject project, string document, string text, string? heading)
    {
        var item = Item(project, document);
        var body = Lines(text).Trim();
        if (body.Length == 0)
        {
            throw new ScrivenerException("The note must not be empty.");
        }

        var title = $"[{clock.GetLocalNow().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}] {(heading is null ? "" : SingleLine(heading, "heading"))}".TrimEnd();
        return Apply(project, item, "append_note", WriteOperation.AppendNote, "appended notes section", "", $"{title}\n{body}", plan =>
        {
            var path = DataFile(item, "notes.rtf");
            var current = plan.Read(path);
            var paragraphs = body.Split('\n').Select(l => new RtfWriter.Paragraph(l.TrimEnd())).Prepend(new RtfWriter.Paragraph(title, Bold: true));
            if (current is not null && project.ReadNotes(item).PlainText.Length > 0)
            {
                paragraphs = paragraphs.Prepend(new RtfWriter.Paragraph(""));
            }

            plan.Write(path, RtfWriter.Append(current, current ?? Template(project, plan, item, NoteTemplates), paragraphs));
        });
    }

    /// <summary>Sets the label; an empty name removes it.</summary>
    public EditResult SetLabel(ScrivenerProject project, string document, string label)
    {
        var item = Item(project, document);
        var definition = Definition(project.Definitions.Labels, label, "label");
        return EditBinder(project, item, "set_label", "label", project.Definitions.Label(item) ?? "", definition?.Title ?? "",
            editor => editor.SetMetadata(item.Id, "LabelID", definition?.Id));
    }

    /// <summary>Sets the status; an empty name removes it.</summary>
    public EditResult SetStatus(ScrivenerProject project, string document, string status)
    {
        var item = Item(project, document);
        var definition = Definition(project.Definitions.Statuses, status, "status");
        return EditBinder(project, item, "set_status", "status", project.Definitions.Status(item) ?? "", definition?.Title ?? "",
            editor => editor.SetMetadata(item.Id, "StatusID", definition?.Id));
    }

    /// <summary>Adds keywords. Unknown names become new definitions in the project.</summary>
    public EditResult AddKeywords(ScrivenerProject project, string document, IReadOnlyList<string> keywords)
    {
        var item = Item(project, document);
        var names = Names(keywords);
        var known = project.Definitions.Keywords;
        List<string> created = [.. names.Where(n => !known.Any(k => Same(k.Title, n)))];
        var before = project.Definitions.KeywordsOf(item);
        List<string> added = [.. names.Select(n => known.FirstOrDefault(k => Same(k.Title, n))?.Title ?? n).Where(n => !before.Any(b => Same(b, n)))];
        return EditBinder(project, item, "add_keywords", "keywords", string.Join("; ", before), string.Join("; ", before.Concat(added)), editor =>
        {
            var ids = item.KeywordIds.ToList();
            foreach (var name in added)
            {
                ids.Add(known.FirstOrDefault(k => Same(k.Title, name))?.Id ?? editor.AddKeywordDefinition(name));
            }

            editor.SetKeywords(item.Id, ids);
        }) with
        { CreatedKeywords = created };
    }

    /// <summary>Removes keywords from a document. The definitions in the project stay.</summary>
    public EditResult RemoveKeywords(ScrivenerProject project, string document, IReadOnlyList<string> keywords)
    {
        var item = Item(project, document);
        var names = Names(keywords);
        var before = project.Definitions.KeywordsOf(item);
        if (names.Find(n => !before.Any(b => Same(b, n))) is { } missing)
        {
            throw new ScrivenerException($"Document “{item.Title}” does not have the keyword “{missing}”. It has: {string.Join(", ", before)}.");
        }

        List<int> kept = [.. Enumerable.Range(0, before.Count).Where(i => !names.Exists(n => Same(n, before[i])))];
        return EditBinder(project, item, "remove_keywords", "keywords", string.Join("; ", before), string.Join("; ", kept.Select(i => before[i])),
            editor => editor.SetKeywords(item.Id, [.. kept.Select(i => item.KeywordIds[i])]));
    }

    /// <summary>Sets a custom field; an empty value clears it.</summary>
    public EditResult SetCustomMetadata(ScrivenerProject project, string document, string field, string value)
    {
        var item = Item(project, document);
        var fields = project.Definitions.CustomFields;
        List<CustomFieldDefinition> matches = [.. fields.Where(f => Same(f.Title, field) || f.Id == field.Trim())];
        if (matches.Count != 1)
        {
            throw new ScrivenerException(matches.Count == 0
                ? $"There is no custom field “{field}”. Available: {string.Join(", ", fields.Select(f => f.Title))}."
                : $"Several fields have the title “{field}”. Give an ID: {string.Join(", ", matches.Select(f => f.Id))}.");
        }

        var definition = matches[0];
        var raw = Raw(definition, value.Trim());
        var before = item.CustomMetadata.TryGetValue(definition.Id, out var old) ? definition.Display(old) : "";
        return EditBinder(project, item, "set_custom_metadata", definition.Title, before, raw is null ? "" : definition.Display(raw),
            editor => editor.SetCustomMetadata(item.Id, definition.Id, raw));
    }

    /// <summary>Creates a page in the server's folder. A missing folder is created with it.</summary>
    /// <param name="project">Project.</param>
    /// <param name="title">Page title.</param>
    /// <param name="content">Content in Markdown.</param>
    /// <param name="parent">UUID, title or path in the server's folder; an unknown title creates a subfolder.</param>
    public PageResult CreatePage(ScrivenerProject project, string title, string content, string? parent)
    {
        var name = Title(title, "title");
        var body = Content(content);
        var (folder, newFolder) = Parent(project, options.InboxFolderTitle, parent, name);
        var id = NewId();
        var path = PathOf(options.InboxFolderTitle, folder, newFolder, name);
        List<string> created = [];
        var entry = Write(project, new ChangeRequest("create_page", WriteOperation.CreatePage, id, path, "content", "", body), plan =>
            created = AddPage(project, plan, options.InboxFolderTitle, folder, newFolder, id, name, body, _ => { }));
        return new PageResult(id, path, entry, created);
    }

    /// <summary>Creates a document from an article in the wiki folder and writes the link on both sides.</summary>
    public PageResult ImportArticle(ScrivenerProject project, ArticleImport article)
    {
        var name = Title(article.Title, "title");
        var body = Lines(article.Body).Trim('\n');
        var shown = Lines(article.Shown).Trim('\n');
        var synopsis = Lines(article.Summary).Trim();
        var names = article.Tags.Count == 0 ? [] : Names(article.Tags);
        VerifyCharacters(synopsis);
        names.ForEach(n => VerifyCharacters(n));
        var (folder, newFolder) = Parent(project, options.WikiFolderTitle, article.Parent, name);
        var path = PathOf(options.WikiFolderTitle, folder, newFolder, name);
        var known = project.Definitions.Keywords;
        List<string> keywords = [.. names.Select(n => known.FirstOrDefault(k => Same(k.Title, n))?.Title ?? n)];
        List<string> created = [];
        var state = new WikiState(article.WikiPath, article.Base, Rendered(project, shown), synopsis, keywords, name);
        var request = new ChangeRequest("import_from_wiki", WriteOperation.ImportFromWiki, article.DocumentId, path, "wiki article", "", body, state);
        var entry = Write(project, request, plan =>
        {
            created = AddPage(project, plan, options.WikiFolderTitle, folder, newFolder, article.DocumentId, name, shown, editor =>
            {
                editor.SetKeywords(article.DocumentId, [.. keywords.Select(k => known.FirstOrDefault(d => d.Title == k)?.Id ?? editor.AddKeywordDefinition(k))]);
                SetWikiPath(project, editor, article.DocumentId, article.WikiPath);
            }, article.Images);
            if (synopsis.Length > 0)
            {
                plan.Write($"Files/Data/{article.DocumentId}/synopsis.txt", Encoding.UTF8.GetBytes(synopsis));
            }

            plan.Write(WikiPaths.Prefix + article.WikiPath, article.Content);
        });
        return new PageResult(article.DocumentId, path, entry, created) { CreatedKeywords = [.. names.Where(n => !known.Any(k => Same(k.Title, n)))] };
    }

    /// <summary>Writes a new wiki article made from a document, and the link in the project.</summary>
    public ChangeEntry? ExportArticle(ScrivenerProject project, BinderItem item, string wikiPath, byte[] content, string article)
    {
        var state = CurrentState(project, item, wikiPath, article);
        return EditLink(project, item, "export_to_wiki", WriteOperation.ExportToWiki, wikiPath, wikiPath, content, state);
    }

    /// <summary>Removes the link to the wiki. The content stays on both sides.</summary>
    /// <param name="project">Project.</param>
    /// <param name="item">Linked document.</param>
    /// <param name="wikiPath">Article path.</param>
    /// <param name="content">Article without the link; <c>null</c> = do not change it.</param>
    public ChangeEntry? Unlink(ScrivenerProject project, BinderItem item, string wikiPath, byte[]? content) =>
        EditLink(project, item, "unlink", WriteOperation.UnlinkFromWiki, null, wikiPath, content, null);

    /// <summary>The current state of the document, together with the given state of the article.</summary>
    public static WikiState CurrentState(ScrivenerProject project, BinderItem item, string wikiPath, string article) => new(
        wikiPath, article, project.ReadContent(item).ToMarkdown(project.ReadComments(item)), project.ReadSynopsis(item),
        project.Definitions.KeywordsOf(item), item.Title);

    /// <summary>The state a document has after the article is written to it.</summary>
    public static WikiState StateFrom(ScrivenerProject project, string title, ArticleContent article)
    {
        var known = project.Definitions.Keywords;
        return new WikiState(
            article.WikiPath, article.Base, Rendered(project, Lines(article.Shown).Trim('\n')), Lines(article.Summary).Trim(),
            article.Tags.Count == 0 ? [] : [.. Names(article.Tags).Select(n => known.FirstOrDefault(k => Same(k.Title, n))?.Title ?? n)], title);
    }

    /// <summary>Whether writing the article again would improve the look of the document, e.g. because new link targets have appeared.</summary>
    public bool IsOutdated(ScrivenerProject project, BinderItem item, string shown)
    {
        var root = item;
        while (root.Parent is { } parent)
        {
            root = parent;
        }

        // There is no point in offering a pull that would be refused anyway.
        return root.Type == BinderItemTypes.Folder && root.Title == options.WikiFolderTitle && project.ReadComments(item).Count == 0
            && project.ReadContent(item) is var now && MarkdownMerge.Render(Lines(shown).Trim('\n'), project.Styles) is var better
            // Fewer images mean that their files are gone from the wiki, and a refresh would remove them from the document too.
            && better.ImageCount >= now.ImageCount && Look(now) != Look(better);

        static (string, int) Look(RtfDocument document) => (PolishMarkers.ToEnglish(document.ToMarkdown()), document.Paragraphs.Count(p => p.Text.Length > 0 && (p.IsCode || p.IsRow || p.Runs.Any(r => r.Style.Code))));
    }

    public WikiState? LastExchange(ScrivenerProject project, BinderItem item) => writer.LastExchange(project, item.Id);

    /// <summary>Replaces the content, synopsis and keywords of a document with those of the article. The server does not change the title.</summary>
    public PageResult PullArticle(ScrivenerProject project, BinderItem item, ArticleContent article)
    {
        if (project.ReadComments(item).Count > 0)
        {
            throw new ScrivenerException($"Document “{item.Title}” has comments or footnotes, and replacing the content would remove them.");
        }

        var state = StateFrom(project, item.Title, article);
        var body = Lines(article.Body).Trim('\n');
        var shown = Lines(article.Shown).Trim('\n');
        VerifyCharacters(state.Synopsis);
        var known = project.Definitions.Keywords;
        List<string> created = [.. state.Keywords.Where(n => !known.Any(k => k.Title == n))];
        created.ForEach(n => VerifyCharacters(n));
        var before = project.ReadContent(item).ToMarkdown();
        var request = new ChangeRequest("pull_from_wiki", WriteOperation.PullFromWiki, item.Id, item.Path, "wiki article", before, body, state);
        var entry = Write(project, request, plan =>
        {
            var scrivx = Path.GetFileName(project.ScrivxPath);
            var editor = new ScrivxEditor(plan.Read(scrivx)!);
            editor.SetKeywords(item.Id, [.. state.Keywords.Select(k => known.FirstOrDefault(d => d.Title == k)?.Id ?? editor.AddKeywordDefinition(k))]);
            editor.Touch(item.Id, clock.GetLocalNow());
            plan.Write(scrivx, editor.ToBytes());
            var content = plan.Read(DataFile(item, "content.rtf"));
            if (body.Length > 0 || content is not null)
            {
                WritePage(project, plan, item.Id, shown, content ?? Template(project, plan, null, PageTemplates), article.Images);
            }

            if (state.Synopsis != project.ReadSynopsis(item))
            {
                plan.Write(DataFile(item, "synopsis.txt"), state.Synopsis.Length == 0 ? null : Encoding.UTF8.GetBytes(state.Synopsis));
            }

            plan.Write(WikiPaths.Prefix + article.WikiPath, article.Content);
        });
        return new PageResult(item.Id, item.Path, entry, []) { CreatedKeywords = created };
    }

    /// <summary>Writes changes from a document to an existing article. The project does not change.</summary>
    public ChangeEntry? PushArticle(ScrivenerProject project, BinderItem item, string wikiPath, string before, string after, byte[] content) => Write(
        project,
        new ChangeRequest("push_to_wiki", WriteOperation.PushToWiki, item.Id, item.Path, "wiki article", before, after, CurrentState(project, item, wikiPath, after)),
        plan => plan.Write(WikiPaths.Prefix + wikiPath, content));

    /// <summary>Saves the version from Scrivener next to the article. Changes neither side.</summary>
    public ChangeEntry? SaveConflict(ScrivenerProject project, BinderItem item, string tool, string path, string article) => Write(
        project, new ChangeRequest(tool, WriteOperation.SaveWikiConflict, item.Id, item.Path, "conflict copy", "", article),
        plan => plan.Write(WikiPaths.Prefix + path, Encoding.UTF8.GetBytes(article)));

    private ChangeEntry? EditLink(
        ScrivenerProject project, BinderItem item, string tool, WriteOperation operation, string? link, string wikiPath, byte[]? content, WikiState? state)
    {
        var request = new ChangeRequest(
            tool, operation, item.Id, item.Path, "wiki link", project.Definitions.WikiPath(item) ?? "", link ?? "", state);
        return Write(project, request, plan =>
        {
            var scrivx = Path.GetFileName(project.ScrivxPath);
            var editor = new ScrivxEditor(plan.Read(scrivx)!);
            SetWikiPath(project, editor, item.Id, link);
            editor.Touch(item.Id, clock.GetLocalNow());
            plan.Write(scrivx, editor.ToBytes());
            if (content is not null)
            {
                plan.Write(WikiPaths.Prefix + wikiPath, content);
            }
        });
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

    /// <summary>Replaces the content of a page created by the server. Overwrites the author's changes only on explicit request.</summary>
    public PageResult UpdatePage(ScrivenerProject project, string document, string content, bool overwrite)
    {
        var item = Item(project, document);
        var body = Content(content);
        var comments = project.ReadComments(item);
        var before = project.ReadContent(item).ToMarkdown(comments);
        // WritePolicy recognizes a server page by this entry; here it serves to detect later changes by the author.
        if (writer.LastPageContent(project, item.Id) is { } last)
        {
            if (comments.Count > 0)
            {
                throw new ScrivenerException($"The page “{item.Title}” has comments or footnotes, and replacing the content would remove them. Create a new page.");
            }

            if (project.ReadContent(item).ImageCount > 0)
            {
                throw new ScrivenerException($"The page “{item.Title}” has images, and replacing the content would remove them. Create a new page.");
            }

            if (!overwrite && Rendered(project, last) != before)
            {
                throw new ScrivenerException(
                    $"The page “{item.Title}” has changed since the server last wrote it, probably because the author edited it. " +
                    "Read it with read_document and take those changes into account. With the author's consent, use overwrite=true.");
            }

            if (Rendered(project, body) == before)
            {
                return new PageResult(item.Id, item.Path, null, []);
            }
        }

        var entry = Write(project, new ChangeRequest("update_page", WriteOperation.UpdatePage, item.Id, item.Path, "content", before, body), plan =>
        {
            var scrivx = Path.GetFileName(project.ScrivxPath);
            var editor = new ScrivxEditor(plan.Read(scrivx)!);
            editor.Touch(item.Id, clock.GetLocalNow());
            plan.Write(scrivx, editor.ToBytes());
            WritePage(project, plan, item.Id, body, plan.Read(DataFile(item, "content.rtf")) ?? Template(project, plan, null, PageTemplates));
        });
        return new PageResult(item.Id, item.Path, entry, []);
    }

    /// <summary>The Markdown the server will read from a document written from <paramref name="markdown"/>.</summary>
    private static string Rendered(ScrivenerProject project, string markdown) => MarkdownMerge.Render(markdown, project.Styles).ToMarkdown();

    /// <summary>Adds a document and the missing folders above it. Returns the titles of the created folders.</summary>
    private List<string> AddPage(
        ScrivenerProject project, ChangePlan plan, string rootTitle, BinderItem? folder, string? newFolder, string id, string name, string body,
        Action<ScrivxEditor> edit, Func<string, RtfImage?>? images = null)
    {
        var scrivx = Path.GetFileName(project.ScrivxPath);
        var editor = new ScrivxEditor(plan.Read(scrivx)!);
        var now = clock.GetLocalNow();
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
            WritePage(project, plan, id, body, Template(project, plan, null, PageTemplates), images);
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

    private static string PathOf(string rootTitle, BinderItem? folder, string? newFolder, string name) =>
        string.Join('/', new[] { folder?.Path ?? rootTitle, newFolder, name }.OfType<string>());

    private static void WritePage(ScrivenerProject project, ChangePlan plan, string id, string content, byte[]? template, Func<string, RtfImage?>? images = null)
    {
        var (rtf, styles) = RtfWriter.FromMarkdown(content, template, project.Styles, images);
        plan.Write($"Files/Data/{id}/content.rtf", rtf);
        plan.Write($"Files/Data/{id}/content.styles", styles);
    }

    /// <summary>Place of a new document in the server's folder. Refuses when the title already exists there.</summary>
    private static (BinderItem? Folder, string? NewFolder) Parent(ScrivenerProject project, string rootTitle, string? reference, string name)
    {
        var root = project.Roots.FirstOrDefault(r => r.Type == BinderItemTypes.Folder && r.Title == rootTitle);
        var (folder, newFolder) = Find();
        return newFolder is null && folder?.Children.FirstOrDefault(c => Same(c.Title, name)) is { } existing
            ? throw new ScrivenerException($"The folder “{folder.Path}” already has “{existing.Title}” ({existing.Id}). Change the existing document or choose another title or subfolder.")
            : (folder, newFolder);

        (BinderItem? Folder, string? NewFolder) Find()
        {
            if (string.IsNullOrWhiteSpace(reference))
            {
                return (root, null);
            }

            var key = reference.Trim().Trim('/');
            List<BinderItem> matches = [.. (root?.SelfAndDescendants() ?? [])
                .Where(i => Same(i.Id, key) || Same(i.Title, key) || Same(i.Path, key) || Same(i.Path, $"{rootTitle}/{key}"))];
            return matches.Count switch
            {
                1 => (matches[0], null),
                0 when key.Contains('/', StringComparison.Ordinal) || Guid.TryParse(key, out _) => throw new ScrivenerException(
                    $"The folder “{rootTitle}” has no “{reference}”. Documents are created only in that folder. Give the title of a new subfolder without a slash."),
                0 => (root, Title(key, "parent")),
                _ => throw new ScrivenerException(
                    $"“{reference}” matches {matches.Count} items. Give a UUID:\n" + string.Join('\n', matches.Select(m => $"- {m.Id}  {m.Path}"))),
            };
        }
    }

    private static string NewId() => Guid.NewGuid().ToString("D").ToUpperInvariant();

    private static string Title(string value, string name)
    {
        var title = SingleLine(value, name);
        return title.Length > 0 ? VerifyCharacters(title) : throw new ScrivenerException($"The value “{name}” must not be empty.");
    }

    private static string Content(string text)
    {
        var body = Lines(text).Trim('\n');
        return string.IsNullOrWhiteSpace(body) ? throw new ScrivenerException("The page content must not be empty.") : body;
    }

    private static string? Raw(CustomFieldDefinition field, string value)
    {
        if (value.Length == 0)
        {
            return null;
        }

        switch (field.Type)
        {
            case "Text":
                return SingleLine(value, field.Title);
            case "Checkbox" when Yes.Contains(value, StringComparer.OrdinalIgnoreCase):
                return "Yes";
            case "Checkbox" when No.Contains(value, StringComparer.OrdinalIgnoreCase):
                return null;
            case "Checkbox":
                throw new ScrivenerException($"The field “{field.Title}” accepts only “yes” or “no”.");
            case "List":
                return field.Options.FirstOrDefault(o => Same(o.Title, value))?.Id ?? throw new ScrivenerException(
                    $"The field “{field.Title}” has no option “{value}”. Available: {string.Join(", ", field.Options.Select(o => o.Title))}.");
            case "Date" when DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var date):
                return ScrivxEditor.FormatDate(new DateTimeOffset(date));
            case "Date":
                throw new ScrivenerException($"The field “{field.Title}” is a date. Give it as yyyy-mm-dd.");
            default:
                throw new ScrivenerException($"The field “{field.Title}” has the unknown type {field.Type}, so the server does not change it.");
        }
    }

    private EditResult EditBinder(
        ScrivenerProject project, BinderItem item, string tool, string field, string before, string after, Action<ScrivxEditor> edit)
    {
        // The same state must not change the file merely through a new modification date.
        return before == after
            ? new EditResult(item.Path, field, before, after, null, [])
            : Apply(project, item, tool, WriteOperation.SetMetadata, field, before, after, plan =>
            {
                var path = Path.GetFileName(project.ScrivxPath);
                var editor = new ScrivxEditor(plan.Read(path)!);
                edit(editor);
                editor.Touch(item.Id, clock.GetLocalNow());
                plan.Write(path, editor.ToBytes());
            });
    }

    private EditResult Apply(
        ScrivenerProject project, BinderItem item, string tool, WriteOperation operation, string field, string before, string after, Action<ChangePlan> plan)
    {
        var entry = Write(project, new ChangeRequest(tool, operation, item.Id, item.Path, field, before, after), plan);
        return new EditResult(item.Path, field, before, after, entry, []);
    }

    private ChangeEntry? Write(ScrivenerProject project, ChangeRequest request, Action<ChangePlan> plan)
    {
        VerifyCharacters(request.After ?? "");
        return writer.Apply(project, request, plan);
    }

    private static string VerifyCharacters(string text)
    {
        try
        {
            return XmlConvert.VerifyXmlChars(text);
        }
        catch (XmlException e)
        {
            throw new ScrivenerException("The text contains forbidden control characters.", e);
        }
    }

    /// <summary>File from which a new RTF takes its font and page: the first existing one, in the order of names and then of the binder.</summary>
    private static byte[]? Template(ScrivenerProject project, ChangePlan plan, BinderItem? item, string[] fileNames)
    {
        var candidates = (item is null ? project.Items() : project.Items().Prepend(item)).Where(i => Guid.TryParseExact(i.Id, "D", out _)).ToList();
        return fileNames
            .SelectMany(name => candidates.Select(i => DataFile(i, name)))
            .Where(path => File.Exists(Path.Combine([project.DirectoryPath, .. path.Split('/')])))
            .Select(plan.Read)
            .FirstOrDefault();
    }

    private static BinderItem Item(ScrivenerProject project, string document) => project.Find(document);

    private static string DataFile(BinderItem item, string name) => $"Files/Data/{item.Id}/{name}";

    private static NamedDefinition? Definition(IReadOnlyList<NamedDefinition> definitions, string name, string kind)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var available = definitions.Where(d => d.Id != ProjectDefinitions.NoneId).ToList();
        return available.Find(d => Same(d.Title, name))
            ?? throw new ScrivenerException($"There is no {kind} “{name}”. Available: {string.Join(", ", available.Select(d => d.Title))}.");
    }

    private static List<string> Names(IReadOnlyList<string> keywords)
    {
        List<string> names = [.. keywords.Select(k => SingleLine(k, "keyword")).Where(k => k.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];
        return names.Count > 0 ? names : throw new ScrivenerException("Give at least one keyword.");
    }

    private static string SingleLine(string value, string name)
    {
        var trimmed = value.Trim();
        return trimmed.AsSpan().IndexOfAny('\r', '\n') < 0
            ? trimmed
            : throw new ScrivenerException($"The value “{name}” must fit on one line.");
    }

    private static string Lines(string text) => text.ReplaceLineEndings("\n");

    private static bool Same(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
}
