using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Dialects.WhenChoosingDialect;

public sealed class ForUnknownName
{
    [Test]
    public async Task IsRefusedWithList() =>
        await Assert.That(Assert.Throws<ScrivenerException>(() => TestParts.Dialects.Named("org")).Message).Contains("markdown, wikilinks");
}