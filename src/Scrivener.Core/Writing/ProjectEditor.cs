using System.Globalization;
using System.Text;
using System.Xml;
using Scrivener.Core.Model;
using Scrivener.Core.Project;
using Scrivener.Core.Rtf;

namespace Scrivener.Core.Writing;

/// <summary>Wynik operacji. <see cref="Entry"/> jest <c>null</c>, gdy projekt już miał żądany stan.</summary>
public sealed record EditResult(string Document, string Field, string Before, string After, ChangeEntry? Entry, IReadOnlyList<string> CreatedKeywords);

/// <summary>Zmiany synops, notatek i metadanych. Każda idzie przez <see cref="ProjectWriter"/>.</summary>
public sealed class ProjectEditor(ProjectWriter writer, TimeProvider clock)
{
    private static readonly string[] TemplateFiles = ["notes.rtf", "content.rtf"];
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
        return Apply(project, item, "append_note", WriteOperation.AppendNote, "notatki", "", $"{title}\n{body}", plan =>
        {
            var path = DataFile(item, "notes.rtf");
            var current = plan.Read(path);
            var paragraphs = body.Split('\n').Select(l => new RtfWriter.Paragraph(l.TrimEnd())).Prepend(new RtfWriter.Paragraph(title, Bold: true));
            if (current is not null && project.ReadNotes(item).PlainText.Length > 0)
            {
                paragraphs = paragraphs.Prepend(new RtfWriter.Paragraph(""));
            }

            plan.Write(path, RtfWriter.Append(current, current ?? Template(project, plan, item), paragraphs));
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
        try
        {
            XmlConvert.VerifyXmlChars(after);
        }
        catch (XmlException e)
        {
            throw new ScrivenerException("Tekst zawiera niedozwolone znaki sterujące.", e);
        }

        var entry = writer.Apply(project, new ChangeRequest(tool, operation, item.Id, item.Path, field, before, after), plan);
        return new EditResult(item.Path, field, before, after, entry, []);
    }

    /// <summary>Dokument, z którego nowa notatka przejmie czcionkę: najpierw czyjeś notatki, potem dowolna treść.</summary>
    private static byte[]? Template(ScrivenerProject project, ChangePlan plan, BinderItem item)
    {
        var candidates = project.Items().Prepend(item).Where(i => Guid.TryParseExact(i.Id, "D", out _)).ToList();
        return TemplateFiles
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
