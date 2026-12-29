using System.Globalization;
using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Services;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;


namespace Scrivener.Core.Writing.Services;

/// <summary>Changes to synopses, notes and metadata. Each goes through <see cref="ProjectWriter"/>.</summary>
public sealed class ProjectEditor
{
    private static readonly string[] NoteTemplates = ["notes.rtf", "content.rtf"];
    private static readonly string[] Yes = ["yes", "true", "1", PolishMarkers.Yes];
    private static readonly string[] No = ["no", "false", "0", PolishMarkers.No];

    private readonly TimeProvider _clock;
    private readonly IRtfWriter _rtfWriter;
    private readonly IEditPlans _plans;
    private readonly IEditText _text;

    public ProjectEditor(TimeProvider clock, IRtfWriter rtfWriter, IEditPlans plans, IEditText text)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(rtfWriter);
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(text);

        _clock = clock;
        _rtfWriter = rtfWriter;
        _plans = plans;
        _text = text;
    }

    public EditResult SetSynopsis(ScrivenerProject project, string document, string text)
    {
        var item = project.Find(document);
        var value = _text.Lines(text).Trim();
        return _plans.Apply(project, item, ToolNames.SetSynopsis, WriteOperation.SetSynopsis, "synopsis", project.ReadSynopsis(item), value,
            // Scrivener does not keep an empty synopsis in a file.
            plan => plan.Write(item.DataFile("synopsis.txt"), value.Length == 0 ? null : Encoding.UTF8.GetBytes(value)));
    }

    public EditResult AppendNote(ScrivenerProject project, string document, string text, string? heading)
    {
        var item = project.Find(document);
        var body = _text.Lines(text).Trim();
        if (body.Length == 0)
        {
            throw new ScrivenerException("The note must not be empty.");
        }

        var title = $"[{_clock.GetLocalNow().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}] {(heading is null ? "" : _text.SingleLine(heading, "heading"))}".TrimEnd();
        return _plans.Apply(project, item, ToolNames.AppendNote, WriteOperation.AppendNote, "appended notes section", "", $"{title}\n{body}", plan =>
        {
            var path = item.DataFile("notes.rtf");
            var current = plan.Read(path);
            var paragraphs = body.Split('\n').Select(l => new PlainParagraph(l.TrimEnd())).Prepend(new PlainParagraph(title, Bold: true));
            if (current is not null && project.ReadNotes(item).PlainText.Length > 0)
            {
                paragraphs = paragraphs.Prepend(new PlainParagraph(""));
            }

            plan.Write(path, _rtfWriter.Append(current, current ?? _plans.Template(project, plan, item, NoteTemplates), paragraphs));
        });
    }

    /// <summary>Sets the label; an empty name removes it.</summary>
    public EditResult SetLabel(ScrivenerProject project, string document, string label)
    {
        var item = project.Find(document);
        var definition = Definition(project.Definitions.Labels, label, "label");
        return _plans.EditBinder(project, item, ToolNames.SetLabel, "label", project.Definitions.Label(item) ?? "", definition?.Title ?? "",
            editor => editor.SetMetadata(item.Id, "LabelID", definition?.Id));
    }

    /// <summary>Sets the status; an empty name removes it.</summary>
    public EditResult SetStatus(ScrivenerProject project, string document, string status)
    {
        var item = project.Find(document);
        var definition = Definition(project.Definitions.Statuses, status, "status");
        return _plans.EditBinder(project, item, ToolNames.SetStatus, "status", project.Definitions.Status(item) ?? "", definition?.Title ?? "",
            editor => editor.SetMetadata(item.Id, "StatusID", definition?.Id));
    }

    /// <summary>Adds keywords. Unknown names become new definitions in the project.</summary>
    public EditResult AddKeywords(ScrivenerProject project, string document, IReadOnlyList<string> keywords)
    {
        var item = project.Find(document);
        var names = _text.Names(keywords);
        var known = project.Definitions.Keywords;
        List<string> created = [.. names.Where(n => !known.Any(k => _text.Same(k.Title, n)))];
        var before = project.Definitions.KeywordsOf(item);
        List<string> added = [.. names.Select(n => known.FirstOrDefault(k => _text.Same(k.Title, n))?.Title ?? n).Where(n => !before.Any(b => _text.Same(b, n)))];
        return _plans.EditBinder(project, item, ToolNames.AddKeywords, "keywords", string.Join("; ", before), string.Join("; ", before.Concat(added)), editor =>
        {
            var ids = item.KeywordIds.ToList();
            foreach (var name in added)
            {
                ids.Add(known.FirstOrDefault(k => _text.Same(k.Title, name))?.Id ?? editor.AddKeywordDefinition(name));
            }

            editor.SetKeywords(item.Id, ids);
        }) with
        { CreatedKeywords = created };
    }

    /// <summary>Removes keywords from a document. The definitions in the project stay.</summary>
    public EditResult RemoveKeywords(ScrivenerProject project, string document, IReadOnlyList<string> keywords)
    {
        var item = project.Find(document);
        var names = _text.Names(keywords);
        var before = project.Definitions.KeywordsOf(item);
        if (names.Find(n => !before.Any(b => _text.Same(b, n))) is { } missing)
        {
            throw new ScrivenerException($"Document “{item.Title}” does not have the keyword “{missing}”. It has: {string.Join(", ", before)}.");
        }

        List<int> kept = [.. Enumerable.Range(0, before.Count).Where(i => !names.Exists(n => _text.Same(n, before[i])))];
        return _plans.EditBinder(project, item, ToolNames.RemoveKeywords, "keywords", string.Join("; ", before), string.Join("; ", kept.Select(i => before[i])),
            editor => editor.SetKeywords(item.Id, [.. kept.Select(i => item.KeywordIds[i])]));
    }

    /// <summary>Sets a custom field; an empty value clears it.</summary>
    public EditResult SetCustomMetadata(ScrivenerProject project, string document, string field, string value)
    {
        var item = project.Find(document);
        var fields = project.Definitions.CustomFields;
        List<CustomFieldDefinition> matches = [.. fields.Where(f => _text.Same(f.Title, field) || f.Id == field.Trim())];
        if (matches.Count != 1)
        {
            throw new ScrivenerException(matches.Count == 0
                ? $"There is no custom field “{field}”. Available: {string.Join(", ", fields.Select(f => f.Title))}."
                : $"Several fields have the title “{field}”. Give an ID: {string.Join(", ", matches.Select(f => f.Id))}.");
        }

        var definition = matches[0];
        var raw = Raw(definition, value.Trim());
        var before = item.CustomMetadata.TryGetValue(definition.Id, out var old) ? definition.Display(old) : "";
        return _plans.EditBinder(project, item, ToolNames.SetCustomMetadata, definition.Title, before, raw is null ? "" : definition.Display(raw),
            editor => editor.SetCustomMetadata(item.Id, definition.Id, raw));
    }

    private string? Raw(CustomFieldDefinition field, string value)
    {
        return value.Length == 0
            ? null
            : field.Type switch
            {
                "Text" => _text.SingleLine(value, field.Title),
                "Checkbox" when Yes.Contains(value, StringComparer.OrdinalIgnoreCase) => "Yes",
                "Checkbox" when No.Contains(value, StringComparer.OrdinalIgnoreCase) => null,
                "Checkbox" => throw new ScrivenerException($"The field “{field.Title}” accepts only “yes” or “no”."),
                "List" => field.Options.FirstOrDefault(o => _text.Same(o.Title, value))?.Id ?? throw new ScrivenerException(
                                    $"The field “{field.Title}” has no option “{value}”. Available: {string.Join(", ", field.Options.Select(o => o.Title))}."),
                // Midnight of that day where the author is, which the clock knows.
                "Date" when DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) =>
                    ScrivxEditor.FormatDate(new DateTimeOffset(date, _clock.LocalTimeZone.GetUtcOffset(date))),
                "Date" => throw new ScrivenerException($"The field “{field.Title}” is a date. Give it as yyyy-mm-dd."),
                _ => throw new ScrivenerException($"The field “{field.Title}” has the unknown type {field.Type}, so the server does not change it."),
            };
    }

    private NamedDefinition? Definition(IReadOnlyList<NamedDefinition> definitions, string name, string kind)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var available = definitions.Where(d => d.Id != ProjectDefinitions.NoneId).ToList();
        return available.Find(d => _text.Same(d.Title, name))
            ?? throw new ScrivenerException($"There is no {kind} “{name}”. Available: {string.Join(", ", available.Select(d => d.Title))}.");
    }
}