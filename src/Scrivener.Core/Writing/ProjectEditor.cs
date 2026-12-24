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

/// <summary>Wynik operacji. <see cref="Entry"/> jest <c>null</c>, gdy projekt już miał żądany stan.</summary>
public sealed record EditResult(string Document, string Field, string Before, string After, ChangeEntry? Entry, IReadOnlyList<string> CreatedKeywords);

/// <summary>Wynik zapisu strony. <see cref="Entry"/> jest <c>null</c>, gdy strona już miała tę treść.</summary>
public sealed record PageResult(string Id, string Document, ChangeEntry? Entry, IReadOnlyList<string> CreatedFolders)
{
    public IReadOnlyList<string> CreatedKeywords { get; init; } = [];
}

/// <summary>Artykuł wiki do zapisania w powiązanym dokumencie.</summary>
/// <param name="WikiPath">Ścieżka artykułu względem katalogu wiki.</param>
/// <param name="Body">Treść w Markdown.</param>
/// <param name="Shown">Treść w postaci, w jakiej ma ją pokazać dokument.</param>
/// <param name="Summary">Synopsa.</param>
/// <param name="Tags">Keywordy; nieznane powstaną w projekcie.</param>
/// <param name="Base">Artykuł bez bloku <c>scrivener:</c>.</param>
/// <param name="Content">Plik artykułu z zapisanym powiązaniem.</param>
/// <param name="Images">Obrazy, do których odwołuje się <paramref name="Shown"/>.</param>
public sealed record ArticleContent(string WikiPath, string Body, string Shown, string Summary, IReadOnlyList<string> Tags, string Base, byte[] Content,
    Func<string, RtfImage?>? Images = null);

/// <summary>Artykuł wiki do utworzenia w projekcie.</summary>
/// <param name="DocumentId">UUID nowego dokumentu, już wpisany w <paramref name="Content"/>.</param>
/// <param name="WikiPath">Ścieżka artykułu względem katalogu wiki.</param>
/// <param name="Title">Tytuł dokumentu.</param>
/// <param name="Body">Treść w Markdown.</param>
/// <param name="Shown">Treść w postaci, w jakiej ma ją pokazać dokument.</param>
/// <param name="Summary">Synopsa.</param>
/// <param name="Tags">Keywordy; nieznane powstaną w projekcie.</param>
/// <param name="Parent">Podfolder w folderze wiki.</param>
/// <param name="Base">Artykuł bez bloku <c>scrivener:</c>.</param>
/// <param name="Content">Plik artykułu z zapisanym powiązaniem.</param>
/// <param name="Images">Obrazy, do których odwołuje się <paramref name="Shown"/>.</param>
public sealed record ArticleImport(
    string DocumentId, string WikiPath, string Title, string Body, string Shown, string Summary, IReadOnlyList<string> Tags, string? Parent, string Base, byte[] Content,
    Func<string, RtfImage?>? Images = null);

/// <summary>Zmiany synops, notatek, metadanych i stron serwera. Każda idzie przez <see cref="ProjectWriter"/>.</summary>
public sealed class ProjectEditor(ProjectWriter writer, ServerOptions options, TimeProvider clock)
{
    private static readonly string[] NoteTemplates = ["notes.rtf", "content.rtf"];
    private static readonly string[] PageTemplates = ["content.rtf"];
    private static readonly string[] Yes = ["tak", "yes", "true", "1"];
    private static readonly string[] No = ["nie", "no", "false", "0"];

    public EditResult SetSynopsis(ScrivenerProject project, string document, string text)
    {
        var item = Item(project, document);
        var value = Lines(text).Trim();
        return Apply(project, item, "set_synopsis", WriteOperation.SetSynopsis, "synopsa", project.ReadSynopsis(item), value,
            // Pustej synopsy Scrivener nie trzyma w pliku.
            plan => plan.Write(DataFile(item, "synopsis.txt"), value.Length == 0 ? null : Encoding.UTF8.GetBytes(value)));
    }

    public EditResult AppendNote(ScrivenerProject project, string document, string text, string? heading)
    {
        var item = Item(project, document);
        var body = Lines(text).Trim();
        if (body.Length == 0)
        {
            throw new ScrivenerException("Notatka nie może być pusta.");
        }

        var title = $"[{clock.GetLocalNow().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}] {(heading is null ? "" : SingleLine(heading, "heading"))}".TrimEnd();
        return Apply(project, item, "append_note", WriteOperation.AppendNote, "dopisana sekcja notatek", "", $"{title}\n{body}", plan =>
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

    /// <summary>Ustawia etykietę; pusta nazwa ją usuwa.</summary>
    public EditResult SetLabel(ScrivenerProject project, string document, string label)
    {
        var item = Item(project, document);
        var definition = Definition(project.Definitions.Labels, label, "etykiety");
        return EditBinder(project, item, "set_label", "etykieta", project.Definitions.Label(item) ?? "", definition?.Title ?? "",
            editor => editor.SetMetadata(item.Id, "LabelID", definition?.Id));
    }

    /// <summary>Ustawia status; pusta nazwa go usuwa.</summary>
    public EditResult SetStatus(ScrivenerProject project, string document, string status)
    {
        var item = Item(project, document);
        var definition = Definition(project.Definitions.Statuses, status, "statusu");
        return EditBinder(project, item, "set_status", "status", project.Definitions.Status(item) ?? "", definition?.Title ?? "",
            editor => editor.SetMetadata(item.Id, "StatusID", definition?.Id));
    }

    /// <summary>Dodaje keywordy. Nieznane nazwy stają się nowymi definicjami w projekcie.</summary>
    public EditResult AddKeywords(ScrivenerProject project, string document, IReadOnlyList<string> keywords)
    {
        var item = Item(project, document);
        var names = Names(keywords);
        var known = project.Definitions.Keywords;
        List<string> created = [.. names.Where(n => !known.Any(k => Same(k.Title, n)))];
        var before = project.Definitions.KeywordsOf(item);
        List<string> added = [.. names.Select(n => known.FirstOrDefault(k => Same(k.Title, n))?.Title ?? n).Where(n => !before.Any(b => Same(b, n)))];
        return EditBinder(project, item, "add_keywords", "keywordy", string.Join("; ", before), string.Join("; ", before.Concat(added)), editor =>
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

    /// <summary>Usuwa keywordy z dokumentu. Definicje w projekcie zostają.</summary>
    public EditResult RemoveKeywords(ScrivenerProject project, string document, IReadOnlyList<string> keywords)
    {
        var item = Item(project, document);
        var names = Names(keywords);
        var before = project.Definitions.KeywordsOf(item);
        if (names.Find(n => !before.Any(b => Same(b, n))) is { } missing)
        {
            throw new ScrivenerException($"Dokument „{item.Title}” nie ma keywordu „{missing}”. Ma: {string.Join(", ", before)}.");
        }

        List<int> kept = [.. Enumerable.Range(0, before.Count).Where(i => !names.Exists(n => Same(n, before[i])))];
        return EditBinder(project, item, "remove_keywords", "keywordy", string.Join("; ", before), string.Join("; ", kept.Select(i => before[i])),
            editor => editor.SetKeywords(item.Id, [.. kept.Select(i => item.KeywordIds[i])]));
    }

    /// <summary>Ustawia pole własne; pusta wartość czyści pole.</summary>
    public EditResult SetCustomMetadata(ScrivenerProject project, string document, string field, string value)
    {
        var item = Item(project, document);
        var fields = project.Definitions.CustomFields;
        List<CustomFieldDefinition> matches = [.. fields.Where(f => Same(f.Title, field) || f.Id == field.Trim())];
        if (matches.Count != 1)
        {
            throw new ScrivenerException(matches.Count == 0
                ? $"Nie ma pola własnego „{field}”. Dostępne: {string.Join(", ", fields.Select(f => f.Title))}."
                : $"Kilka pól ma tytuł „{field}”. Podaj ID: {string.Join(", ", matches.Select(f => f.Id))}.");
        }

        var definition = matches[0];
        var raw = Raw(definition, value.Trim());
        var before = item.CustomMetadata.TryGetValue(definition.Id, out var old) ? definition.Display(old) : "";
        return EditBinder(project, item, "set_custom_metadata", definition.Title, before, raw is null ? "" : definition.Display(raw),
            editor => editor.SetCustomMetadata(item.Id, definition.Id, raw));
    }

    /// <summary>Tworzy stronę w folderze serwera. Brakujący folder powstaje razem z nią.</summary>
    /// <param name="project">Projekt.</param>
    /// <param name="title">Tytuł strony.</param>
    /// <param name="content">Treść w Markdown.</param>
    /// <param name="parent">UUID, tytuł albo ścieżka w folderze serwera; nieznany tytuł tworzy podfolder.</param>
    public PageResult CreatePage(ScrivenerProject project, string title, string content, string? parent)
    {
        var name = Title(title, "title");
        var body = Content(content);
        var (folder, newFolder) = Parent(project, options.InboxFolderTitle, parent, name);
        var id = NewId();
        var path = PathOf(options.InboxFolderTitle, folder, newFolder, name);
        List<string> created = [];
        var entry = Write(project, new ChangeRequest("create_page", WriteOperation.CreatePage, id, path, "treść", "", body), plan =>
            created = AddPage(project, plan, options.InboxFolderTitle, folder, newFolder, id, name, body, _ => { }));
        return new PageResult(id, path, entry, created);
    }

    /// <summary>Tworzy w folderze wiki dokument z artykułu i zapisuje powiązanie po obu stronach.</summary>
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
        var request = new ChangeRequest("import_from_wiki", WriteOperation.ImportFromWiki, article.DocumentId, path, "artykuł wiki", "", body, state);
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

    /// <summary>Zapisuje nowy artykuł wiki utworzony z dokumentu i powiązanie w projekcie.</summary>
    public ChangeEntry? ExportArticle(ScrivenerProject project, BinderItem item, string wikiPath, byte[] content, string article)
    {
        var state = CurrentState(project, item, wikiPath, article);
        return EditLink(project, item, "export_to_wiki", WriteOperation.ExportToWiki, wikiPath, wikiPath, content, state);
    }

    /// <summary>Usuwa powiązanie z wiki. Treść zostaje po obu stronach.</summary>
    /// <param name="project">Projekt.</param>
    /// <param name="item">Powiązany dokument.</param>
    /// <param name="wikiPath">Ścieżka artykułu.</param>
    /// <param name="content">Artykuł bez powiązania; <c>null</c> = nie zmieniaj go.</param>
    public ChangeEntry? Unlink(ScrivenerProject project, BinderItem item, string wikiPath, byte[]? content) =>
        EditLink(project, item, "unlink", WriteOperation.UnlinkFromWiki, null, wikiPath, content, null);

    /// <summary>Stan dokumentu w tej chwili, razem z podanym stanem artykułu.</summary>
    public static WikiState CurrentState(ScrivenerProject project, BinderItem item, string wikiPath, string article) => new(
        wikiPath, article, project.ReadContent(item).ToMarkdown(project.ReadComments(item)), project.ReadSynopsis(item),
        project.Definitions.KeywordsOf(item), item.Title);

    /// <summary>Stan, jaki dokument ma po zapisaniu w nim artykułu.</summary>
    public static WikiState StateFrom(ScrivenerProject project, string title, ArticleContent article)
    {
        var known = project.Definitions.Keywords;
        return new WikiState(
            article.WikiPath, article.Base, Rendered(project, Lines(article.Shown).Trim('\n')), Lines(article.Summary).Trim(),
            article.Tags.Count == 0 ? [] : [.. Names(article.Tags).Select(n => known.FirstOrDefault(k => Same(k.Title, n))?.Title ?? n)], title);
    }

    /// <summary>Czy ponowne zapisanie artykułu poprawiłoby wygląd dokumentu, np. pojawiły się nowe cele linków.</summary>
    public bool IsOutdated(ScrivenerProject project, BinderItem item, string shown)
    {
        var root = item;
        while (root.Parent is { } parent)
        {
            root = parent;
        }

        // Tam, gdzie pull i tak odmówi, nie ma czego proponować.
        return root.Type == BinderItemTypes.Folder && root.Title == options.WikiFolderTitle && project.ReadComments(item).Count == 0
            && project.ReadContent(item) is var now && MarkdownMerge.Render(Lines(shown).Trim('\n'), project.Styles) is var better
            // Mniej obrazów oznacza, że ich pliki zniknęły z wiki, a odświeżenie usunęłoby je także z dokumentu.
            && better.ImageCount >= now.ImageCount && Look(now) != Look(better);

        static (string, int) Look(RtfDocument document) => (document.ToMarkdown(), document.Paragraphs.Count(p => p.Text.Length > 0 && (p.IsCode || p.IsRow || p.Runs.Any(r => r.Style.Code))));
    }

    public WikiState? LastExchange(ScrivenerProject project, BinderItem item) => writer.LastExchange(project, item.Id);

    /// <summary>Zastępuje treść, synopsę i keywordy dokumentu tymi z artykułu. Tytułu serwer nie zmienia.</summary>
    public PageResult PullArticle(ScrivenerProject project, BinderItem item, ArticleContent article)
    {
        if (project.ReadComments(item).Count > 0)
        {
            throw new ScrivenerException($"Dokument „{item.Title}” ma komentarze lub przypisy, a zastąpienie treści by je usunęło.");
        }

        var state = StateFrom(project, item.Title, article);
        var body = Lines(article.Body).Trim('\n');
        var shown = Lines(article.Shown).Trim('\n');
        VerifyCharacters(state.Synopsis);
        var known = project.Definitions.Keywords;
        List<string> created = [.. state.Keywords.Where(n => !known.Any(k => k.Title == n))];
        created.ForEach(n => VerifyCharacters(n));
        var before = project.ReadContent(item).ToMarkdown();
        var request = new ChangeRequest("pull_from_wiki", WriteOperation.PullFromWiki, item.Id, item.Path, "artykuł wiki", before, body, state);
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

    /// <summary>Zapisuje w istniejącym artykule zmiany z dokumentu. Projekt się nie zmienia.</summary>
    public ChangeEntry? PushArticle(ScrivenerProject project, BinderItem item, string wikiPath, string before, string after, byte[] content) => Write(
        project,
        new ChangeRequest("push_to_wiki", WriteOperation.PushToWiki, item.Id, item.Path, "artykuł wiki", before, after, CurrentState(project, item, wikiPath, after)),
        plan => plan.Write(WikiPaths.Prefix + wikiPath, content));

    /// <summary>Zapisuje wersję ze Scrivenera obok artykułu. Żadnej ze stron nie zmienia.</summary>
    public ChangeEntry? SaveConflict(ScrivenerProject project, BinderItem item, string tool, string path, string article) => Write(
        project, new ChangeRequest(tool, WriteOperation.SaveWikiConflict, item.Id, item.Path, "kopia konfliktowa", "", article),
        plan => plan.Write(WikiPaths.Prefix + path, Encoding.UTF8.GetBytes(article)));

    private ChangeEntry? EditLink(
        ScrivenerProject project, BinderItem item, string tool, WriteOperation operation, string? link, string wikiPath, byte[]? content, WikiState? state)
    {
        var request = new ChangeRequest(
            tool, operation, item.Id, item.Path, "powiązanie z wiki", project.Definitions.WikiPath(item) ?? "", link ?? "", state);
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
            throw new ScrivenerException($"Pole własne „{field.Title}” ma typ {field.Type}, a powiązanie z wiki wymaga pola tekstowego.");
        }

        editor.SetCustomMetadata(id, field?.Id ?? editor.AddTextField(ProjectDefinitions.WikiPathTitle), path);
    }

    /// <summary>Zastępuje treść strony utworzonej przez serwer. Zmiany autora nadpisuje tylko na wyraźne życzenie.</summary>
    public PageResult UpdatePage(ScrivenerProject project, string document, string content, bool overwrite)
    {
        var item = Item(project, document);
        var body = Content(content);
        var comments = project.ReadComments(item);
        var before = project.ReadContent(item).ToMarkdown(comments);
        // Po tym wpisie WritePolicy rozpoznaje stronę serwera, a tu służy do wykrycia późniejszych zmian autora.
        if (writer.LastPageContent(project, item.Id) is { } last)
        {
            if (comments.Count > 0)
            {
                throw new ScrivenerException($"Strona „{item.Title}” ma komentarze lub przypisy, a zastąpienie treści by je usunęło. Utwórz nową stronę.");
            }

            if (project.ReadContent(item).ImageCount > 0)
            {
                throw new ScrivenerException($"Strona „{item.Title}” ma obrazy, a zastąpienie treści by je usunęło. Utwórz nową stronę.");
            }

            if (!overwrite && Rendered(project, last) != before)
            {
                throw new ScrivenerException(
                    $"Strona „{item.Title}” zmieniła się od ostatniego zapisu serwera, prawdopodobnie edytował ją autor. " +
                    "Przeczytaj ją przez read_document i uwzględnij te zmiany. Po zgodzie autora użyj overwrite=true.");
            }

            if (Rendered(project, body) == before)
            {
                return new PageResult(item.Id, item.Path, null, []);
            }
        }

        var entry = Write(project, new ChangeRequest("update_page", WriteOperation.UpdatePage, item.Id, item.Path, "treść", before, body), plan =>
        {
            var scrivx = Path.GetFileName(project.ScrivxPath);
            var editor = new ScrivxEditor(plan.Read(scrivx)!);
            editor.Touch(item.Id, clock.GetLocalNow());
            plan.Write(scrivx, editor.ToBytes());
            WritePage(project, plan, item.Id, body, plan.Read(DataFile(item, "content.rtf")) ?? Template(project, plan, null, PageTemplates));
        });
        return new PageResult(item.Id, item.Path, entry, []);
    }

    /// <summary>Markdown, jaki serwer odczyta z dokumentu zapisanego z <paramref name="markdown"/>.</summary>
    private static string Rendered(ScrivenerProject project, string markdown) => MarkdownMerge.Render(markdown, project.Styles).ToMarkdown();

    /// <summary>Dodaje dokument i brakujące foldery nad nim. Zwraca tytuły utworzonych folderów.</summary>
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

    /// <summary>Miejsce nowego dokumentu w folderze serwera. Odmawia, gdy jest tam już taki tytuł.</summary>
    private static (BinderItem? Folder, string? NewFolder) Parent(ScrivenerProject project, string rootTitle, string? reference, string name)
    {
        var root = project.Roots.FirstOrDefault(r => r.Type == BinderItemTypes.Folder && r.Title == rootTitle);
        var (folder, newFolder) = Find();
        return newFolder is null && folder?.Children.FirstOrDefault(c => Same(c.Title, name)) is { } existing
            ? throw new ScrivenerException($"W folderze „{folder.Path}” jest już „{existing.Title}” ({existing.Id}). Zmień istniejący dokument albo wybierz inny tytuł lub podfolder.")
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
                    $"W folderze „{rootTitle}” nie ma „{reference}”. Dokumenty powstają tylko w nim. Podaj tytuł nowego podfolderu bez ukośnika."),
                0 => (root, Title(key, "parent")),
                _ => throw new ScrivenerException(
                    $"„{reference}” pasuje do {matches.Count} elementów. Podaj UUID:\n" + string.Join('\n', matches.Select(m => $"- {m.Id}  {m.Path}"))),
            };
        }
    }

    private static string NewId() => Guid.NewGuid().ToString("D").ToUpperInvariant();

    private static string Title(string value, string name)
    {
        var title = SingleLine(value, name);
        return title.Length > 0 ? VerifyCharacters(title) : throw new ScrivenerException($"Wartość „{name}” nie może być pusta.");
    }

    private static string Content(string text)
    {
        var body = Lines(text).Trim('\n');
        return string.IsNullOrWhiteSpace(body) ? throw new ScrivenerException("Treść strony nie może być pusta.") : body;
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
                throw new ScrivenerException($"Pole „{field.Title}” przyjmuje tylko „tak” albo „nie”.");
            case "List":
                return field.Options.FirstOrDefault(o => Same(o.Title, value))?.Id ?? throw new ScrivenerException(
                    $"Pole „{field.Title}” nie ma opcji „{value}”. Dostępne: {string.Join(", ", field.Options.Select(o => o.Title))}.");
            case "Date" when DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var date):
                return ScrivxEditor.FormatDate(new DateTimeOffset(date));
            case "Date":
                throw new ScrivenerException($"Pole „{field.Title}” to data. Podaj ją jako rrrr-mm-dd.");
            default:
                throw new ScrivenerException($"Pole „{field.Title}” ma nieznany typ {field.Type}, więc serwer go nie zmienia.");
        }
    }

    private EditResult EditBinder(
        ScrivenerProject project, BinderItem item, string tool, string field, string before, string after, Action<ScrivxEditor> edit)
    {
        // Ten sam stan nie może zmienić pliku tylko przez nową datę modyfikacji.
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
            throw new ScrivenerException("Tekst zawiera niedozwolone znaki sterujące.", e);
        }
    }

    /// <summary>Plik, z którego nowy RTF przejmie czcionkę i stronę: pierwszy istniejący, w kolejności nazw, a potem bindera.</summary>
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
            ?? throw new ScrivenerException($"Nie ma {kind} „{name}”. Dostępne: {string.Join(", ", available.Select(d => d.Title))}.");
    }

    private static List<string> Names(IReadOnlyList<string> keywords)
    {
        List<string> names = [.. keywords.Select(k => SingleLine(k, "keyword")).Where(k => k.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];
        return names.Count > 0 ? names : throw new ScrivenerException("Podaj co najmniej jeden keyword.");
    }

    private static string SingleLine(string value, string name)
    {
        var trimmed = value.Trim();
        return trimmed.AsSpan().IndexOfAny('\r', '\n') < 0
            ? trimmed
            : throw new ScrivenerException($"Wartość „{name}” musi mieścić się w jednym wierszu.");
    }

    private static string Lines(string text) => text.ReplaceLineEndings("\n");

    private static bool Same(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
}
