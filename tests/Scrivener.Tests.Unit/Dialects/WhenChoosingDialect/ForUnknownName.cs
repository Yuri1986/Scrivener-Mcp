using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Dialects.WhenChoosingDialect;

public sealed class ForUnknownName
{
    [Fact]
    public void IsRefusedWithList() =>
        Assert.Contains("markdown, wikilinks", Assert.Throws<ScrivenerException>(() => TestParts.Dialects.Named("org")).Message, StringComparison.Ordinal);
}