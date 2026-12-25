using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Models;

namespace Scrivener.Tests.Unit.Updates.WhenParsingVersion;

public sealed class ForReleaseNumbers
{
    [Fact]
    public void OrdersThemLikeReleases()
    {
        string[] ordered = ["0.9.9", "1.0.0-dev.2", "1.0.0-dev.10", "1.0.0-rc.1", "1.0.0", "1.0.1-dev.1", "1.2.0", "1.10.0"];

        Assert.Equal(ordered, ordered.Reverse().Select(ReleaseVersion.Parse).Order().Select(v => v.ToString()));
        Assert.True(ReleaseVersion.Parse("0.0.0").IsNewerThan(new ReleaseVersion(0, 0, 0, ReleaseKind.Local, 0)));
        Assert.Equal(ReleaseVersion.Parse("1.2.0"), ReleaseVersion.TryParse("v1.2.0+abcdef"));
    }

    [Theory]
    [InlineData("0.0.0-local")]
    [InlineData("1.0")]
    [InlineData("1.0.0-beta.1")]
    [InlineData("1.0.0/../2.0.0")]
    [InlineData("99999999999.0.0")]
    [InlineData(null)]
    public void RejectsOtherText(string? text) => Assert.Null(ReleaseVersion.TryParse(text));

    [Fact]
    public void UnknownChannel_IsRefused() => Assert.Throws<ScrivenerException>(() => ReleaseVersion.ParseChannel("nightly"));
}