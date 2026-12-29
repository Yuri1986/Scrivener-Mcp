using System.Text.RegularExpressions;

using Scrivener.Core.Text.Abstractions;

namespace Scrivener.Core.Text.Services;

/// <summary>
/// Markers that versions up to 1.0.0-rc.1 wrote in Polish. They remain in the change journal and in exported articles, so texts are
/// compared in the English form: otherwise an update of the server would look like a change made by the author.
/// </summary>
public sealed partial class PolishMarkers : IPolishMarkers
{
    /// <summary>The word in the marker of an image, <c>![obraz]</c>.</summary>
    public const string ImageWord = "obraz";

    /// <summary>"Yes" as the author may say it for a yes/no field, because the author's prompts may be in Polish.</summary>
    public const string Yes = "tak";

    /// <summary>"No" as the author may say it for a yes/no field.</summary>
    public const string No = "nie";

    public string ToEnglish(string markdown) => Marker().Replace(markdown, m => m.Value switch
    {
        "![" + ImageWord + "]" => "![image]",
        "[Adnotacja: " => "[Annotation: ",
        "Przypis: " => "Footnote: ",
        _ => "Comment: ",
    });

    [GeneratedRegex(@"!\[" + ImageWord + @"\](?!\()|\[Adnotacja: |(?<=^\[\^[0-9]+\]: )(?:Przypis|Komentarz): ", RegexOptions.Multiline)]
    private static partial Regex Marker();
}