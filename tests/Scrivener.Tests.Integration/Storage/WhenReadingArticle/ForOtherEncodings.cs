using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Integration.Storage.WhenReadingArticle;

public sealed class ForOtherEncodings : WikiReadingTestBase
{
    [Test]
    public async Task AreRefused()
    {
        File.WriteAllBytes(Path.Combine(Temporary, "old.md"), [0xB9, 0xEA]);

        await Assert.That(Assert.Throws<ScrivenerException>(() => TestParts.Wiki(Temporary).Read("old")).Message).Contains("UTF-8");
    }
}