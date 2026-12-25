using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingSearchIndex;

public sealed class ShouldKeepScrivenersBytes : SearchIndexTestBase
{
    [Fact]
    public void AfterReadAndWrite()
    {
        var original = File.ReadAllBytes(IndexPath);
        Assert.Equal(original, TestParts.Xml.ToBytes(TestParts.Xml.Load(original)));
    }
}