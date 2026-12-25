using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Integration.Storage.WhenOpeningWiki;

public sealed class ForMissingRoot : WikiReadingTestBase
{
    [Test]
    public async Task IsRefused() =>
        await Assert.That(Assert.Throws<ScrivenerException>(() => TestParts.Wiki(Path.Combine(Temporary, "missing"))).Message).Contains("does not exist");
}