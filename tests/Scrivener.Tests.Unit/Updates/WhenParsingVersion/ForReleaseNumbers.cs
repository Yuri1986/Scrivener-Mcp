using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Models;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Unit.Updates.WhenParsingVersion;

public sealed class ForReleaseNumbers
{
    [Test]
    public async Task OrdersThemLikeReleases()
    {
        string[] ordered = ["0.9.9", "1.0.0-dev.2", "1.0.0-dev.10", "1.0.0-rc.1", "1.0.0", "1.0.1-dev.1", "1.2.0", "1.10.0"];

        await Assert.That(ordered.Reverse().Select(ReleaseVersion.Parse).Order().Select(v => v.ToString())).IsEquivalentTo(ordered, CollectionOrdering.Matching);
        await Assert.That(ReleaseVersion.Parse("0.0.0").IsNewerThan(new ReleaseVersion(0, 0, 0, ReleaseKind.Local, 0))).IsTrue();
        await Assert.That(ReleaseVersion.TryParse("v1.2.0+abcdef")).IsEqualTo(ReleaseVersion.Parse("1.2.0"));
    }

    [Test]
    [Arguments("0.0.0-local")]
    [Arguments("1.0")]
    [Arguments("1.0.0-beta.1")]
    [Arguments("1.0.0/../2.0.0")]
    [Arguments("99999999999.0.0")]
    [Arguments(null)]
    public async Task RejectsOtherText(string? text) => await Assert.That(ReleaseVersion.TryParse(text)).IsNull();

    [Test]
    public void UnknownChannel_IsRefused() => Assert.Throws<ScrivenerException>(() => ReleaseVersion.ParseChannel("nightly"));
}