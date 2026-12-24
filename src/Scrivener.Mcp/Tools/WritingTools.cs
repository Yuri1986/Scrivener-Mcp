using System.ComponentModel;
using ModelContextProtocol.Server;
using Scrivener.Core.Project;
using Scrivener.Core.Writing;
using Scrivener.Mcp.Hosting;

namespace Scrivener.Mcp.Tools;

/// <summary>Writing operations. Each goes through <see cref="ProjectWriter"/>.</summary>
[McpServerToolType]
public sealed class WritingTools(ProjectSession session, ProjectWriter writer, ProjectEditor editor, WikiReminder reminder)
{
    private const string Requirements = " Requires AllowWrites=true and the project closed in Scrivener. Can be undone with undo_last_change.";
    private const string Markdown = "Markdown: paragraphs, headings # and ##, lists, quotes >, tables, code, **bold**, *italics* and http(s) links. " +
        "Every line is a separate paragraph. Other syntax stays in the text literally";
    private const string DocumentDescription = "UUID, title or path in the binder";

    [McpServerTool(Name = "set_synopsis", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Replaces the synopsis of a document. An empty text removes the synopsis." + Requirements)]
    public WriteResult SetSynopsis([Description(DocumentDescription)] string document, [Description("The whole new synopsis, plain text")] string text) =>
        session.Use(project => Reminded(project, document, WriteResult.From(editor.SetSynopsis(project, document, text))));

    [McpServerTool(Name = "append_note", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Appends a dated section at the end of a document's notes. Existing notes stay unchanged." + Requirements)]
    public WriteResult AppendNote(
        [Description(DocumentDescription)] string document,
        [Description("Note content, plain text")] string text,
        [Description("Section heading")] string? heading = null) =>
        session.Use(project => WriteResult.From(editor.AppendNote(project, document, text, heading)));

    [McpServerTool(Name = "set_label", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Sets the label of a document to one that exists in the project. An empty name removes the label." + Requirements)]
    public WriteResult SetLabel([Description(DocumentDescription)] string document, [Description("Label name")] string label) =>
        session.Use(project => WriteResult.From(editor.SetLabel(project, document, label)));

    [McpServerTool(Name = "set_status", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Sets the status of a document to one that exists in the project. An empty name removes the status." + Requirements)]
    public WriteResult SetStatus([Description(DocumentDescription)] string document, [Description("Status name")] string status) =>
        session.Use(project => WriteResult.From(editor.SetStatus(project, document, status)));

    [McpServerTool(Name = "add_keywords", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Adds keywords to a document. An unknown keyword is created in the project, so check the existing ones first " +
        "with list_metadata_definitions." + Requirements)]
    public WriteResult AddKeywords([Description(DocumentDescription)] string document, [Description("Keywords to add")] string[] keywords) =>
        session.Use(project => Reminded(project, document, WriteResult.From(editor.AddKeywords(project, document, keywords))));

    [McpServerTool(Name = "remove_keywords", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Takes keywords off a document. Their definitions stay in the project." + Requirements)]
    public WriteResult RemoveKeywords([Description(DocumentDescription)] string document, [Description("Keywords to remove")] string[] keywords) =>
        session.Use(project => Reminded(project, document, WriteResult.From(editor.RemoveKeywords(project, document, keywords))));

    [McpServerTool(Name = "set_custom_metadata", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Sets an existing custom field of a document. An empty value clears the field." + Requirements)]
    public WriteResult SetCustomMetadata(
        [Description(DocumentDescription)] string document,
        [Description("Field title")] string field,
        [Description("Text, name of a list option, date yyyy-mm-dd or yes/no")] string value) =>
        session.Use(project => WriteResult.From(editor.SetCustomMetadata(project, document, field, value)));

    [McpServerTool(Name = "create_page", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Creates a new document in the server's folder (InboxFolderTitle, “Claude Folder” by default), never in the manuscript. " +
        "The folder is created on first use." + Requirements)]
    public PageWriteResult CreatePage(
        [Description("Page title")] string title,
        [Description(Markdown)] string content,
        [Description("Subfolder in the server's folder: UUID, title or path. An unknown title creates a subfolder")] string? parent = null) =>
        session.Use(project => PageWriteResult.From(editor.CreatePage(project, title, content, parent)));

    [McpServerTool(Name = "update_page", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Replaces the whole content of a page created with create_page. Does not change other documents. " +
        "Refuses when the author has changed the page since the server last wrote it." + Requirements)]
    public PageWriteResult UpdatePage(
        [Description(DocumentDescription)] string document,
        [Description("The whole new content. " + Markdown)] string content,
        [Description("true overwrites the author's changes; only with their consent")] bool overwrite = false) =>
        session.Use(project => PageWriteResult.From(editor.UpdatePage(project, document, content, overwrite)));

    [McpServerTool(Name = "undo_last_change", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Undoes the last change this server wrote to the project. Does not undo the author's changes in Scrivener, and refuses " +
        "when the changed files are newer. Further calls undo earlier changes.")]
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
        r.Entry is null ? "no change: the document already had this value" : "written",
        r.Document, r.Field, r.Before, r.After, r.CreatedKeywords.Count > 0 ? r.CreatedKeywords : null);
}

public sealed record PageWriteResult(string Status, string Id, string Document, IReadOnlyList<string>? CreatedFolders)
{
    public static PageWriteResult From(PageResult r) => new(
        r.Entry is null ? "no change: the page already had this content" : "written", r.Id, r.Document, r.CreatedFolders.Count > 0 ? r.CreatedFolders : null);
}

public sealed record ChangeSummary(DateTimeOffset Time, string Tool, string Document, string Field, string? Before, string? After, string? Reminder = null)
{
    public static ChangeSummary From(ChangeEntry e) => new(e.Time, e.Tool, e.Document, e.Field, e.Before, e.After);
}
