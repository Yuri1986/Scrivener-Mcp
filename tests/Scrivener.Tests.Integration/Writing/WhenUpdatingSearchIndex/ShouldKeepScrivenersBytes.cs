using Scrivener.Tests.Common.Composition.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingSearchIndex;

public sealed class ShouldKeepScrivenersBytes : SearchIndexTestBase
{
    [Test]
    public async Task AfterReadAndWrite()
    {
        var original = File.ReadAllBytes(IndexPath);
        await Assert.That(TestParts.Xml.ToBytes(TestParts.Xml.Load(original))).IsEquivalentTo(original, CollectionOrdering.Matching);
    }
}