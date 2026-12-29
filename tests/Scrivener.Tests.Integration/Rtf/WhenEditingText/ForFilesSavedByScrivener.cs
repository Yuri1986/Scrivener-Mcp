using System.Text.RegularExpressions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Rtf.WhenEditingText;

public sealed partial class ForFilesSavedByScrivener
{
    public static IEnumerable<string> Files() => Directory.EnumerateFiles(TestProject.FixturesDirectory, "*.rtf", SearchOption.AllDirectories)
        .Select(f => Path.GetRelativePath(TestProject.FixturesDirectory, f));

    /// <summary>Every word that occurs once is replaced in turn, and nothing else may change.</summary>
    [Test]
    [MethodDataSource(nameof(Files))]
    public async Task EveryWordCanBeReplaced(string file)
    {
        var rtf = await File.ReadAllBytesAsync(Path.Combine(TestProject.FixturesDirectory, file));
        var document = TestParts.Rtf.Read(rtf);
        var text = document.PlainText;
        List<string> words = [.. Word().Matches(text).Select(m => m.Value).Distinct().Where(w => text.IndexOf(w, StringComparison.Ordinal) == text.LastIndexOf(w, StringComparison.Ordinal))];
        await Assert.That(words).IsNotEmpty();

        foreach (var word in words)
        {
            var edited = TestParts.TextEditor.Replace(rtf, word, "1 żółw — „x”")!;

            await Assert.That(TestParts.Structure.IsSame(rtf, edited)).IsTrue();
            await Assert.That(TestParts.Rtf.Read(edited).ToMarkdown()).IsEqualTo(document.ToMarkdown().Replace(word, "1 żółw — „x”", StringComparison.Ordinal));
        }
    }

    /// <summary>Random passages, also across paragraphs, lists, tables and links: the result is exactly what was asked for, or a refusal.</summary>
    [Test]
    [MethodDataSource(nameof(Files))]
    public async Task AnyPassageIsReplacedExactlyOrRefused(string file)
    {
        var rtf = await File.ReadAllBytesAsync(Path.Combine(TestProject.FixturesDirectory, file));
        var text = Paragraphs(rtf);
        var random = new Random(4);
        var replaced = 0;
        for (var i = 0; i < 300; i++)
        {
            var start = random.Next(text.Length);
            var passage = text.Substring(start, random.Next(1, Math.Min(80, text.Length - start) + 1));
            var words = passage.Split(' ');
            var replacement = random.Next(4) switch
            {
                0 => "",
                1 => string.Join(' ', words.Where(_ => random.Next(3) > 0)),
                2 => string.Join(' ', words.Select(w => random.Next(3) > 0 ? w : "7 żab\n—")),
                _ => passage + "\nNowy {akapit}.",
            };
            try
            {
                // The same words again change nothing, and then the file is as it was.
                var edited = TestParts.TextEditor.Replace(rtf, passage, replacement) ?? rtf;

                await Assert.That(Paragraphs(edited)).IsEqualTo(Joined(text[..start] + replacement + text[(start + passage.Length)..]));
                await Assert.That(TestParts.Structure.IsSame(rtf, edited)).IsTrue();
                replaced++;
            }
            catch (ScrivenerException)
            {
                // Refused: an ambiguous passage or a place that is not only text.
            }
        }

        await Assert.That(replaced).IsGreaterThan(30);

        static string Paragraphs(byte[] rtf) => Joined(TestParts.Rtf.Read(rtf).PlainText);

        static string Joined(string text) => Gap().Replace(text, "\n").Trim();
    }

    [GeneratedRegex(@"\s*\n\s*")]
    private static partial Regex Gap();

    [GeneratedRegex(@"\p{L}{4,}")]
    private static partial Regex Word();
}