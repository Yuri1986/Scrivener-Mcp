using System.ComponentModel;

using ModelContextProtocol.Server;

using Scrivener.Core.Common.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Models;
using Scrivener.Core.Writing.Services;
using Scrivener.Mcp.Hosting.Services;
using Scrivener.Mcp.Tools.Models;


namespace Scrivener.Mcp.Tools.Services;

/// <summary>Writing operations. Each goes through <see cref="ProjectWriter"/>.</summary>
[McpServerToolType]
public sealed class WritingTools
{
    private const string Requirements = " Requires AllowWrites=true and the project closed in Scrivener. Can be undone with undo_last_change.";
    private const string Markdown = "Markdown: paragraphs, headings # and ##, lists, quotes >, tables, code, **bold**, *italics*, ~~strikethrough~~, ==highlight== and http(s) links. " +
        "Every line is a separate paragraph. Other syntax stays in the text literally";
    private const string DocumentDescription = "UUID, title or path in the binder";

    private readonly ProjectSession _session;
    private readonly ProjectWriter _writer;
    private readonly ProjectEditor _editor;
    private readonly WikiReminder _reminder;
    private readonly PageEditor _pages;
    private readonly ManuscriptEditor _manuscript;

    public WritingTools(ProjectSession session, ProjectWriter writer, ProjectEditor editor, WikiReminder reminder, PageEditor pages, ManuscriptEditor manuscript)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(reminder);
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(manuscript);

        _session = session;
        _writer = writer;
        _editor = editor;
        _reminder = reminder;
        _pages = pages;
        _manuscript = manuscript;
    }

    [McpServerTool(Name = ToolNames.SetSynopsis, ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Replaces the synopsis of a document. An empty text removes the synopsis." + Requirements)]
    public WriteResult SetSynopsis([Description(DocumentDescription)] string document, [Description("The whole new synopsis, plain text")] string text) =>
        _session.Use(project => Reminded(project, document, WriteResult.From(_editor.SetSynopsis(project, document, text))));

    [McpServerTool(Name = ToolNames.AppendNote, ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Appends a dated section at the end of a document's notes. Existing notes stay unchanged." + Requirements)]
    public WriteResult AppendNote(
        [Description(DocumentDescription)] string document,
        [Description("Note content, plain text")] string text,
        [Description("Section heading")] string? heading = null) =>
        _session.Use(project => WriteResult.From(_editor.AppendNote(project, document, text, heading)));

    [McpServerTool(Name = ToolNames.SetLabel, ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Sets the label of a document to one that exists in the project. An empty name removes the label." + Requirements)]
    public WriteResult SetLabel([Description(DocumentDescription)] string document, [Description("Label name")] string label) =>
        _session.Use(project => WriteResult.From(_editor.SetLabel(project, document, label)));

    [McpServerTool(Name = ToolNames.SetStatus, ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Sets the status of a document to one that exists in the project. An empty name removes the status." + Requirements)]
    public WriteResult SetStatus([Description(DocumentDescription)] string document, [Description("Status name")] string status) =>
        _session.Use(project => WriteResult.From(_editor.SetStatus(project, document, status)));

    [McpServerTool(Name = ToolNames.AddKeywords, ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Adds keywords to a document. An unknown keyword is created in the project, so check the existing ones first " +
        "with list_metadata_definitions." + Requirements)]
    public WriteResult AddKeywords([Description(DocumentDescription)] string document, [Description("Keywords to add")] string[] keywords) =>
        _session.Use(project => Reminded(project, document, WriteResult.From(_editor.AddKeywords(project, document, keywords))));

    [McpServerTool(Name = ToolNames.RemoveKeywords, ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Takes keywords off a document. Their definitions stay in the project." + Requirements)]
    public WriteResult RemoveKeywords([Description(DocumentDescription)] string document, [Description("Keywords to remove")] string[] keywords) =>
        _session.Use(project => Reminded(project, document, WriteResult.From(_editor.RemoveKeywords(project, document, keywords))));

    [McpServerTool(Name = ToolNames.SetCustomMetadata, ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Sets an existing custom field of a document. An empty value clears the field." + Requirements)]
    public WriteResult SetCustomMetadata(
        [Description(DocumentDescription)] string document,
        [Description("Field title")] string field,
        [Description("Text, name of a list option, date yyyy-mm-dd or yes/no")] string value) =>
        _session.Use(project => WriteResult.From(_editor.SetCustomMetadata(project, document, field, value)));

    [McpServerTool(Name = ToolNames.CreatePage, ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Creates a new document in the server's folder (InboxFolderTitle, “Claude Folder” by default), never in the manuscript. " +
        "The folder is created on first use." + Requirements)]
    public PageWriteResult CreatePage(
        [Description("Page title")] string title,
        [Description(Markdown)] string content,
        [Description("Subfolder in the server's folder: UUID, title or path. An unknown title creates a subfolder")] string? parent = null) =>
        _session.Use(project => PageWriteResult.From(_pages.CreatePage(project, title, content, parent)));

    [McpServerTool(Name = ToolNames.UpdatePage, ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Replaces the whole content of a page created with create_page. Does not change other documents. " +
        "Refuses when the author has changed the page since the server last wrote it." + Requirements)]
    public PageWriteResult UpdatePage(
        [Description(DocumentDescription)] string document,
        [Description("The whole new content. " + Markdown)] string content,
        [Description("true overwrites the author's changes; only with their consent")] bool overwrite = false) =>
        _session.Use(project => PageWriteResult.From(_pages.UpdatePage(project, document, content, overwrite ? AuthorChanges.Overwrite : AuthorChanges.Protect)));

    [McpServerTool(Name = ToolNames.EditManuscript, ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Replaces one passage in the text of a manuscript document (Draft folder). Only for changes the author asked for. Give the shortest passage " +
        "that occurs once. Only the words that differ change; formatting, comments, footnotes, links and images stay, and new words look like the ones they replace. " +
        "Refuses when that is not possible. The result shows the changed paragraphs as Markdown: check them. " +
        "Requires AllowManuscriptEdits=true in addition to AllowWrites=true, and the project closed in Scrivener. Can be undone with undo_last_change.")]
    public WriteResult EditManuscript(
        [Description(DocumentDescription)] string document,
        [Description("The passage exactly as in the text, without Markdown marks such as **, #, > or [^1]. A line break is a paragraph boundary")] string find,
        [Description("The new passage, plain text: Markdown marks would stay in the text literally. Empty removes the passage")] string replace) =>
        _session.Use(project => WriteResult.From(_manuscript.Edit(project, document, find, replace)));

    [McpServerTool(Name = ToolNames.UndoLastChange, ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Undoes the last change this server wrote to the project. Does not undo the author's changes in Scrivener, and refuses " +
        "when the changed files are newer. Further calls undo earlier changes.")]
    public ChangeSummary UndoLastChange() => _session.Use(project =>
    {
        var entry = _writer.UndoLast(project);
        return ChangeSummary.From(entry) with { Reminder = _reminder.For(project, entry.DocumentId) };
    });

    private WriteResult Reminded(ScrivenerProject project, string document, WriteResult result) =>
        result with { Reminder = _reminder.For(project, project.Find(document).Id) };
}