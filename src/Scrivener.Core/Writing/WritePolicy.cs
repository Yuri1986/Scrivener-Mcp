using System.Text;
using System.Text.RegularExpressions;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;
using Scrivener.Core.Model;
using Scrivener.Core.Project;
using Scrivener.Core.Rtf;
using Scrivener.Core.Text;

namespace Scrivener.Core.Writing;

/// <summary>
/// Jedyne miejsce, w którym zapada decyzja, czy wolno zapisać. Ocenia gotowy zestaw zmian plików, a nie deklarację narzędzia,
/// więc błąd w narzędziu nie wystarczy, żeby naruszyć manuskrypt. Domyślna odpowiedź to odmowa.
/// </summary>
public sealed partial class WritePolicy(ServerOptions options, ProjectAccess access)
{
    /// <summary>Część nazwy pliku, po której poznaje się kopię konfliktową.</summary>
    public const string ConflictMark = ".conflict-";

    /// <summary>Warunki wstępne każdego zapisu: włączone zapisy, znany format, zamknięty projekt w dozwolonym katalogu.</summary>
    public void DemandWritable(string projectDirectory)
    {
        if (!options.AllowWrites)
        {
            throw Denied("zapisy są wyłączone (AllowWrites=false w konfiguracji serwera)");
        }

        access.Authorize(projectDirectory);
        switch (access.GetOpenState(projectDirectory))
        {
            case OpenState.Open:
                throw Denied("projekt jest otwarty w Scrivenerze. Zamknij go i spróbuj ponownie");
            case OpenState.Locked:
                throw Denied("istnieje Files/user.lock, choć Scrivener tu nie działa. Jeśli to ślad po awarii, otwórz projekt " +
                    "w Scrivenerze i zamknij go normalnie. Jeśli projekt jest otwarty na innym komputerze, zamknij go tam");
        }

        if (!ProjectAccess.HasKnownFormat(projectDirectory))
        {
            throw Denied("nieznana wersja formatu projektu (Files/version.txt)");
        }
    }

    /// <summary>Sprawdza cały zestaw zmian. O tym, czy operacja może zmienić treść dokumentu z tej historii, mówi <paramref name="isServerPage"/>.</summary>
    internal void Demand(
        WriteOperation operation,
        string documentId,
        string scrivxName,
        IReadOnlyList<FileChange> changes,
        ScrivxContent before,
        ScrivxContent after,
        Func<WriteOperation, string, bool> isServerPage)
    {
        foreach (var change in changes)
        {
            if (change.Path == scrivxName)
            {
                DemandBinder(operation, documentId, before, after);
            }
            else if (change.Path.StartsWith(WikiPaths.Prefix, StringComparison.Ordinal))
            {
                DemandArticle(operation, documentId, change, after);
            }
            else if (change.Path != DocsChecksum.Path)
            {
                DemandDocumentFile(operation, change, before, after, isServerPage);
            }
        }
    }

    /// <summary>Artykuły zmieniają tylko operacje wymiany, a manuskrypt nigdy nie trafia do wiki.</summary>
    private void DemandArticle(WriteOperation operation, string documentId, FileChange change, ScrivxContent after)
    {
        if (string.IsNullOrWhiteSpace(options.WikiRoot))
        {
            throw Denied("nie skonfigurowano WikiRoot");
        }

        WikiPaths.Locate(options.WikiRoot, change.Path[WikiPaths.Prefix.Length..]);
        if (change.After is null)
        {
            throw Denied("serwer nie usuwa artykułów wiki");
        }

        if (after.Items.FirstOrDefault(i => i.Id == documentId) is not { IsInDraft: false, IsInTrash: false })
        {
            throw Denied("do wiki trafiają tylko dokumenty spoza manuskryptu i kosza");
        }

        switch (operation)
        {
            case WriteOperation.ExportToWiki when change.Before is null:
            case WriteOperation.PushToWiki when change.Before is not null:
            case WriteOperation.SaveWikiConflict when change.Before is null && change.Path.Contains(ConflictMark, StringComparison.Ordinal):
            case WriteOperation.ImportFromWiki or WriteOperation.PullFromWiki or WriteOperation.UnlinkFromWiki
                when change.Before is not null && WithoutLink(change.Before) == WithoutLink(change.After):
                return;
            default:
                throw Denied($"operacja {operation} nie może tak zmienić artykułu {change.Path}");
        }

        static string WithoutLink(byte[] article) => FrontMatter.RemoveLink(Encoding.UTF8.GetString(article).TrimStart('\uFEFF'));
    }

    private void DemandDocumentFile(
        WriteOperation operation, FileChange change, ScrivxContent before, ScrivxContent after, Func<WriteOperation, string, bool> isServerPage)
    {
        var match = DocumentFile().Match(change.Path);
        if (!match.Success)
        {
            throw Denied($"serwer nie zapisuje pliku {change.Path}");
        }

        var id = match.Groups["id"].Value;
        List<BinderItem> items = [.. before.Items.Concat(after.Items).Where(i => i.Id == id)];
        if (items.Count == 0)
        {
            throw Denied($"dokumentu {id} nie ma w binderze");
        }

        var isNew = !before.Items.Any(i => i.Id == id);
        var item = items[^1];
        switch (match.Groups["file"].Value)
        {
            // Ta reguła jest pierwsza i nie zależy od operacji ani ustawień.
            case "content.rtf" or "content.styles" when items.Exists(i => i.IsInDraft):
                throw Denied($"„{item.Title}” leży w manuskrypcie, a jego treści serwer nigdy nie zmienia");

            // Styli dokument może już nie używać, ale treści serwer nigdy nie usuwa.
            case "content.rtf" or "content.styles" when (change.After is not null || match.Groups["file"].Value == "content.styles")
                && TargetFolder(operation) is { } folder
                && items.TrueForAll(i => IsInside(i, folder)) && (isNew || IsUpdatable(operation, id, isServerPage)):
                return;

            case "content.rtf" or "content.styles":
                throw Denied($"treść dokumentu „{item.Title}” nie należy do stron, które ta operacja może zmieniać");

            case "synopsis.txt" when operation == WriteOperation.SetSynopsis
                || (TargetFolder(operation) is { } folder && items.TrueForAll(i => IsInside(i, folder))):
                return;

            case "notes.rtf" when operation == WriteOperation.AppendNote && change.After is not null && KeepsNotes(change):
                return;

            case "notes.rtf" when operation == WriteOperation.AppendNote:
                throw Denied("do notatek wolno tylko dopisywać, a ta zmiana usunęłaby istniejącą treść");

            default:
                throw Denied($"operacja {operation} nie może zmieniać pliku {change.Path}");
        }
    }

    private void DemandBinder(WriteOperation operation, string documentId, ScrivxContent before, ScrivxContent after)
    {
        if (before.Identifier != after.Identifier)
        {
            throw Denied("zmiana identyfikatora projektu");
        }

        var duplicate = after.Items.GroupBy(i => i.Id, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw Denied($"UUID {duplicate.Key} powtarza się w binderze");
        }

        DemandDefinitionsKept(before.Definitions, after.Definitions);
        var known = before.Items.Select(i => i.Id).ToHashSet();
        DemandSameLevel(before.Roots, after.Roots);

        void DemandSameLevel(IReadOnlyList<BinderItem> old, IReadOnlyList<BinderItem> current)
        {
            foreach (var added in current.Where(i => !known.Contains(i.Id)))
            {
                DemandNewItem(added);
            }

            List<BinderItem> kept = [.. current.Where(i => known.Contains(i.Id))];
            if (!kept.Select(i => i.Id).SequenceEqual(old.Select(i => i.Id)))
            {
                throw Denied("serwer nie przenosi ani nie usuwa elementów bindera");
            }

            foreach (var (o, c) in old.Zip(kept))
            {
                if ((o.Title, o.Type, o.IncludeInCompile) != (c.Title, c.Type, c.IncludeInCompile))
                {
                    throw Denied($"serwer nie zmienia tytułu, typu ani udziału w kompilacji („{o.Title}”)");
                }

                var allowed = operation switch
                {
                    WriteOperation.SetMetadata => true,
                    WriteOperation.ExportToWiki or WriteOperation.UnlinkFromWiki when o.Id == documentId =>
                        SameMetadata(o, c, after.Definitions.CustomFields.Where(f => f.Title == ProjectDefinitions.WikiPathTitle).Select(f => f.Id)),
                    WriteOperation.PullFromWiki when o.Id == documentId => SameMetadata(o, c, [], ignoreKeywords: true),
                    _ => SameMetadata(o, c, []),
                };
                if (!allowed)
                {
                    throw Denied($"operacja {operation} nie może zmieniać metadanych („{o.Title}”)");
                }

                DemandSameLevel(o.Children, c.Children);
            }
        }

        void DemandNewItem(BinderItem item)
        {
            var allowed = operation is WriteOperation.CreatePage or WriteOperation.ImportFromWiki
                && item.Type is BinderItemTypes.Text or BinderItemTypes.Folder
                && Guid.TryParseExact(item.Id, "D", out _)
                && IsInside(item, TargetFolder(operation)!)
                && item.Children.All(c => !known.Contains(c.Id));
            if (!allowed)
            {
                throw Denied($"nowe elementy wolno tworzyć tylko w folderze „{TargetFolder(operation) ?? options.InboxFolderTitle}” („{item.Title}”)");
            }

            foreach (var child in item.Children)
            {
                DemandNewItem(child);
            }
        }
    }

    private static void DemandDefinitionsKept(ProjectDefinitions before, ProjectDefinitions after)
    {
        var kept = before.Labels.All(after.Labels.Contains)
            && before.Statuses.All(after.Statuses.Contains)
            && before.Keywords.All(after.Keywords.Contains)
            && before.CustomFields.All(f => after.CustomFields.Any(a =>
                (a.Id, a.Title, a.Type) == (f.Id, f.Title, f.Type) && f.Options.All(a.Options.Contains)));
        if (!kept)
        {
            throw Denied("serwer nie usuwa ani nie zmienia istniejących etykiet, statusów, keywordów i pól własnych");
        }
    }

    private static bool SameMetadata(BinderItem a, BinderItem b, IEnumerable<string> ignoredFields, bool ignoreKeywords = false) =>
        (a.LabelId, a.StatusId) == (b.LabelId, b.StatusId)
        && (ignoreKeywords || a.KeywordIds.SequenceEqual(b.KeywordIds))
        && a.CustomMetadata.Keys.Union(b.CustomMetadata.Keys).Except(ignoredFields)
            .All(id => a.CustomMetadata.GetValueOrDefault(id) == b.CustomMetadata.GetValueOrDefault(id));

    private static bool KeepsNotes(FileChange change) =>
        change.Before is null
        || RtfDocument.Parse(change.After!).PlainText.StartsWith(RtfDocument.Parse(change.Before).PlainText, StringComparison.Ordinal);

    private static bool IsUpdatable(WriteOperation operation, string id, Func<WriteOperation, string, bool> isServerPage) =>
        operation is WriteOperation.UpdatePage or WriteOperation.PullFromWiki && isServerPage(operation, id);

    private string? TargetFolder(WriteOperation operation) => operation switch
    {
        WriteOperation.CreatePage or WriteOperation.UpdatePage => options.InboxFolderTitle,
        WriteOperation.ImportFromWiki or WriteOperation.PullFromWiki => options.WikiFolderTitle,
        _ => null,
    };

    /// <summary>Folder serwera to zwykły folder najwyższego poziomu; Draft, Research i Kosz mają inne typy.</summary>
    private static bool IsInside(BinderItem item, string folderTitle) =>
        item.Root.Type == BinderItemTypes.Folder && item.Root.Title == folderTitle;

    private static ScrivenerException Denied(string reason) => new($"Odmowa zapisu: {reason}.");

    [GeneratedRegex(@"^Files/Data/(?<id>[0-9A-Fa-f]{8}(-[0-9A-Fa-f]{4}){3}-[0-9A-Fa-f]{12})/(?<file>[a-z.]+)\z", RegexOptions.ExplicitCapture)]
    private static partial Regex DocumentFile();
}
