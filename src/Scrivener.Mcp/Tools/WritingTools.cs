using System.ComponentModel;
using ModelContextProtocol.Server;
using Scrivener.Core.Project;
using Scrivener.Core.Writing;
using Scrivener.Mcp.Hosting;

namespace Scrivener.Mcp.Tools;

/// <summary>Operacje zapisujące. Każda przechodzi przez <see cref="ProjectWriter"/>.</summary>
[McpServerToolType]
public sealed class WritingTools(ProjectSession session, ProjectWriter writer, ProjectEditor editor, WikiReminder reminder)
{
    private const string Requirements = " Wymaga AllowWrites=true i projektu zamkniętego w Scrivenerze. Można cofnąć przez undo_last_change.";
    private const string Markdown = "Markdown: akapity, nagłówki # i ##, listy, cytaty >, tabele, kod, **pogrubienie**, *kursywa* i linki http(s). " +
        "Każdy wiersz to osobny akapit. Inna składnia zostaje w tekście dosłownie";
    private const string DocumentDescription = "UUID, tytuł albo ścieżka w binderze";

    [McpServerTool(Name = "set_synopsis", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Zastępuje synopsę dokumentu. Pusty tekst usuwa synopsę." + Requirements)]
    public WriteResult SetSynopsis([Description(DocumentDescription)] string document, [Description("Cała nowa synopsa, zwykły tekst")] string text) =>
        session.Use(project => Reminded(project, document, WriteResult.From(editor.SetSynopsis(project, document, text))));

    [McpServerTool(Name = "append_note", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Dopisuje sekcję z datą na końcu notatek dokumentu. Istniejące notatki zostają bez zmian." + Requirements)]
    public WriteResult AppendNote(
        [Description(DocumentDescription)] string document,
        [Description("Treść notatki, zwykły tekst")] string text,
        [Description("Nagłówek sekcji")] string? heading = null) =>
        session.Use(project => WriteResult.From(editor.AppendNote(project, document, text, heading)));

    [McpServerTool(Name = "set_label", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Ustawia etykietę dokumentu na jedną z istniejących w projekcie. Pusta nazwa usuwa etykietę." + Requirements)]
    public WriteResult SetLabel([Description(DocumentDescription)] string document, [Description("Nazwa etykiety")] string label) =>
        session.Use(project => WriteResult.From(editor.SetLabel(project, document, label)));

    [McpServerTool(Name = "set_status", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Ustawia status dokumentu na jeden z istniejących w projekcie. Pusta nazwa usuwa status." + Requirements)]
    public WriteResult SetStatus([Description(DocumentDescription)] string document, [Description("Nazwa statusu")] string status) =>
        session.Use(project => WriteResult.From(editor.SetStatus(project, document, status)));

    [McpServerTool(Name = "add_keywords", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Dodaje keywordy do dokumentu. Nieznany keyword zostaje utworzony w projekcie, więc najpierw sprawdź istniejące " +
        "przez list_metadata_definitions." + Requirements)]
    public WriteResult AddKeywords([Description(DocumentDescription)] string document, [Description("Keywordy do dodania")] string[] keywords) =>
        session.Use(project => Reminded(project, document, WriteResult.From(editor.AddKeywords(project, document, keywords))));

    [McpServerTool(Name = "remove_keywords", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Zdejmuje keywordy z dokumentu. Ich definicje zostają w projekcie." + Requirements)]
    public WriteResult RemoveKeywords([Description(DocumentDescription)] string document, [Description("Keywordy do zdjęcia")] string[] keywords) =>
        session.Use(project => Reminded(project, document, WriteResult.From(editor.RemoveKeywords(project, document, keywords))));

    [McpServerTool(Name = "set_custom_metadata", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Ustawia istniejące pole własne dokumentu. Pusta wartość czyści pole." + Requirements)]
    public WriteResult SetCustomMetadata(
        [Description(DocumentDescription)] string document,
        [Description("Tytuł pola")] string field,
        [Description("Tekst, nazwa opcji listy, data rrrr-mm-dd albo tak/nie")] string value) =>
        session.Use(project => WriteResult.From(editor.SetCustomMetadata(project, document, field, value)));

    [McpServerTool(Name = "create_page", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Tworzy nowy dokument w folderze serwera (InboxFolderTitle, domyślnie „Od Claude”), nigdy w manuskrypcie. " +
        "Folder powstaje przy pierwszym użyciu." + Requirements)]
    public PageWriteResult CreatePage(
        [Description("Tytuł strony")] string title,
        [Description(Markdown)] string content,
        [Description("Podfolder w folderze serwera: UUID, tytuł albo ścieżka. Nieznany tytuł tworzy podfolder")] string? parent = null) =>
        session.Use(project => PageWriteResult.From(editor.CreatePage(project, title, content, parent)));

    [McpServerTool(Name = "update_page", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Zastępuje całą treść strony utworzonej przez create_page. Innych dokumentów nie zmienia. " +
        "Odmawia, gdy autor zmienił stronę po ostatnim zapisie serwera." + Requirements)]
    public PageWriteResult UpdatePage(
        [Description(DocumentDescription)] string document,
        [Description("Cała nowa treść. " + Markdown)] string content,
        [Description("true nadpisuje zmiany autora; tylko za jego zgodą")] bool overwrite = false) =>
        session.Use(project => PageWriteResult.From(editor.UpdatePage(project, document, content, overwrite)));

    [McpServerTool(Name = "undo_last_change", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Cofa ostatnią zmianę zapisaną w projekcie przez ten serwer. Nie cofa zmian autora w Scrivenerze i odmawia, " +
        "gdy zmienione pliki są już nowsze. Kolejne wywołania cofają wcześniejsze zmiany.")]
    public ChangeSummary UndoLastChange() => session.Use(project =>
    {
        var entry = writer.UndoLast(project);
        return ChangeSummary.From(entry) with { Reminder = reminder.For(project, entry.DocumentId) };
    });

    private WriteResult Reminded(ScrivenerProject project, string document, WriteResult result) =>
        result with { Reminder = reminder.For(project, project.Find(document).Id) };
}

public sealed record WriteResult(string Status, string Document, string Field, string Before, string After, IReadOnlyList<string>? CreatedKeywords,
    string? Reminder = null)
{
    public static WriteResult From(EditResult r) => new(
        r.Entry is null ? "bez zmian: dokument już miał tę wartość" : "zapisano",
        r.Document, r.Field, r.Before, r.After, r.CreatedKeywords.Count > 0 ? r.CreatedKeywords : null);
}

public sealed record PageWriteResult(string Status, string Id, string Document, IReadOnlyList<string>? CreatedFolders)
{
    public static PageWriteResult From(PageResult r) => new(
        r.Entry is null ? "bez zmian: strona już miała tę treść" : "zapisano", r.Id, r.Document, r.CreatedFolders.Count > 0 ? r.CreatedFolders : null);
}

public sealed record ChangeSummary(DateTimeOffset Time, string Tool, string Document, string Field, string? Before, string? After, string? Reminder = null)
{
    public static ChangeSummary From(ChangeEntry e) => new(e.Time, e.Tool, e.Document, e.Field, e.Before, e.After);
}
