using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Integration.Storage.WhenReadingArticle;

public sealed class ForOtherEncodings : WikiReadingTestBase
{
    [Fact]
    public void AreRefused()
    {
        File.WriteAllBytes(Path.Combine(Temporary, "old.md"), [0xB9, 0xEA]);

        Assert.Contains("UTF-8", Assert.Throws<ScrivenerException>(() => TestParts.Wiki(Temporary).Read("old")).Message, StringComparison.Ordinal);
    }
}