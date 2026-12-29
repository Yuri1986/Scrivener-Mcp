using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Hosting.Services;

namespace Scrivener.Tests.Unit.Hosting.WhenPagingText;

public sealed class ShouldReturnTheWholeText
{
    [Test]
    public async Task InParts()
    {
        var source = string.Concat(Enumerable.Range(0, 100).Select(i => $"line {i} 🙂🙂🙂\n"));
        var pages = new List<string>();
        for (var page = 1; ; page++)
        {
            var text = new Pager().Page(source, page, 300);
            pages.Add(text[..text.IndexOf("\n\n---", StringComparison.Ordinal)] + "\n");
            if (!text.Contains("Continued", StringComparison.Ordinal))
            {
                break;
            }
        }

        await Assert.That(string.Concat(pages)).IsEqualTo(source);
        Assert.Throws<ScrivenerException>(() => new Pager().Page(source, 999, 300));
    }
}