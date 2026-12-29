using Scrivener.Core.Rtf.Models;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Markdown;

public abstract class MarkdownMergeTestBase : IDisposable
{
    protected const string Source =
        "\n# Title ł #\nFirst paragraph.\nSecond line _in italics_.\n\n\n* star\n* second\n  continuation\n  * deep ę\n\n> quote\n>\n> second\n\n```\ncode\n\n  code 2\n```\n1) one\n1) two\n\nThe end.";

    protected TestProject Fixture { get; } = new();
    protected StyleSheet Styles { get; }

    protected MarkdownMergeTestBase() => Styles = Fixture.Open().Styles;

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>A document with the content <paramref name="edited"/> merged into <paramref name="source"/>.</summary>
    protected string Merge(string source, string edited) =>
        TestParts.Merge.Apply(source, TestParts.Merge.Render(edited, Styles), new Dictionary<string, DocumentComment>(), Styles);
}