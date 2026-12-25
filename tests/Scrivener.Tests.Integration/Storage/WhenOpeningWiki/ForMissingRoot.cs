using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Integration.Storage.WhenOpeningWiki;

public sealed class ForMissingRoot : WikiReadingTestBase
{
    [Fact]
    public void IsRefused() =>
        Assert.Contains("does not exist", Assert.Throws<ScrivenerException>(() => TestParts.Wiki(Path.Combine(Temporary, "missing"))).Message, StringComparison.Ordinal);
}