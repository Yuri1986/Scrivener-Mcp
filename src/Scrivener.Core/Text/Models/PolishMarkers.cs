using System.Text.RegularExpressions;

namespace Scrivener.Core.Text.Models;

/// <summary>
/// Markers that versions up to 1.0.0-rc.1 wrote in Polish. They remain in the change journal and in exported articles, so texts are
/// compared in the English form: otherwise an update of the server would look like a change made by the author.
/// </summary>
public static partial class PolishMarkers
{
    public static string ToEnglish(string markdown) => Marker().Replace(markdown, m => m.Value switch
    {
        "![obraz]" => "![image]",
        "[Adnotacja: " => "[Annotation: ",
        "Przypis: " => "Footnote: ",
        _ => "Comment: ",
    });

    [GeneratedRegex(@"!\[obraz\](?!\()|\[Adnotacja: |(?<=^\[\^[0-9]+\]: )(?:Przypis|Komentarz): ", RegexOptions.Multiline)]
    private static partial Regex Marker();
}