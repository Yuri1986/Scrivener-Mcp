using Scrivener.Core.Rtf.Models;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Markdown;

public abstract class MarkdownRoundTripTestBase : IDisposable
{
    protected TestProject Fixture { get; } = new();
    protected StyleSheet Styles { get; }

    protected MarkdownRoundTripTestBase() => Styles = Fixture.Open().Styles;

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
    }

    protected string RoundTrip(string markdown, StyleSheet? sheet = null)
    {
        var (rtf, used) = TestParts.Writer.FromMarkdown(markdown, null, sheet ?? Styles);
        var ids = used is null ? [] : StyleSheet.ParseIds(used);
        return TestParts.Rtf.Read(rtf, Styles.Resolver(ids)).ToMarkdown();
    }
}