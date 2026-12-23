using System.Text.RegularExpressions;

namespace Scrivener.Core.Text;

/// <summary>
/// Blok <c>scrivener:</c> we front-matter artykułu. Edycja działa na tekście, więc pozostałe pola, komentarze i układ zostają bez zmian.
/// </summary>
public static partial class FrontMatter
{
    /// <summary>Długość bloku między wierszami <c>---</c>, razem z nimi; 0, gdy tekst się od niego nie zaczyna.</summary>
    public static (int Length, string Yaml) Find(string text)
    {
        var match = Pattern().Match(text);
        return (match.Length, match.Groups["yaml"].Value);
    }

    /// <summary>Usuwa blok <c>scrivener:</c>, a front-matter, w którym nic innego nie ma, w całości.</summary>
    public static string RemoveLink(string text)
    {
        var match = Pattern().Match(text);
        if (!match.Success || LinkBlock().Match(match.Groups["yaml"].Value) is not { Success: true } block)
        {
            return text;
        }

        var yaml = match.Groups["yaml"];
        return block.Length == yaml.Length ? text[match.Length..] : text.Remove(yaml.Index + block.Index, block.Length);
    }

    /// <summary>Wstawia lub zastępuje blok <c>scrivener:</c>.</summary>
    /// <param name="text">Cały artykuł.</param>
    /// <param name="exists">Czy artykuł ma front-matter; sam wygląd nie wystarcza, bo tak samo wyglądają dwie poziome linie.</param>
    /// <param name="fields">Pola bloku z gotowym zapisem YAML.</param>
    public static string SetLink(string text, bool exists, IEnumerable<(string Name, string Value)> fields)
    {
        var newLine = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var block = $"scrivener:{newLine}{string.Concat(fields.Select(f => $"  {f.Name}: {f.Value}{newLine}"))}";
        if (!exists)
        {
            return $"---{newLine}{block}---{newLine}{text}";
        }

        var yaml = Pattern().Match(text).Groups["yaml"];
        return LinkBlock().Match(yaml.Value) is { Success: true } old
            ? text.Remove(yaml.Index + old.Index, old.Length).Insert(yaml.Index + old.Index, block)
            : text.Insert(yaml.Index + yaml.Length, block);
    }

    /// <summary>Zastępuje, dodaje albo (przy <c>null</c>) usuwa pole najwyższego poziomu. Pozostałe wiersze zostają bez zmian.</summary>
    /// <param name="text">Cały artykuł.</param>
    /// <param name="exists">Czy artykuł ma front-matter.</param>
    /// <param name="name">Nazwa pola.</param>
    /// <param name="lines">Wiersze YAML razem z nazwą pola.</param>
    public static string SetField(string text, bool exists, string name, IReadOnlyList<string>? lines)
    {
        var newLine = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var field = string.Concat((lines ?? []).Select(l => l + newLine));
        if (!exists)
        {
            return field.Length == 0 ? text : $"---{newLine}{field}---{newLine}{text}";
        }

        var yaml = Pattern().Match(text).Groups["yaml"];
        // Lista może być bez wcięcia, a tekst wielowierszowy zawierać puste wiersze.
        var old = Regex.Match(yaml.Value, $@"^{Regex.Escape(name)}[ \t]*:[^\n]*\n(?:(?:[ \t]+|-[ \t])[^\n]*\n|[ \t]*\r?\n(?=[ \t]+\S))*", RegexOptions.Multiline);
        if (old.Success)
        {
            return text.Remove(yaml.Index + old.Index, old.Length).Insert(yaml.Index + old.Index, field);
        }

        var link = LinkBlock().Match(yaml.Value);
        return text.Insert(yaml.Index + (link.Success ? link.Index : yaml.Length), field);
    }

    [GeneratedRegex(@"\A---[ \t]*\r?\n(?<yaml>(?:.*?\n)??)(?:---|\.\.\.)[ \t]*(?:\r?\n|\z)", RegexOptions.Singleline)]
    private static partial Regex Pattern();

    [GeneratedRegex(@"^scrivener:[^\n]*\n(?:[ \t]+[^\n]*\n)*", RegexOptions.Multiline)]
    private static partial Regex LinkBlock();
}
