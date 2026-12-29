using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Models;

namespace Scrivener.Tests.Unit.Updates.WhenParsingChannel;

public sealed class ForChannelNames
{
    [Test]
    [Arguments(null, "stable")]
    [Arguments("", "stable")]
    [Arguments("stable", "stable")]
    [Arguments(" RC ", "rc")]
    [Arguments("dev", "dev")]
    public async Task ReadsThemRegardlessOfCaseAndSpaces(string? text, string expected) =>
        await Assert.That(UpdateChannel.Parse(text).ToString()).IsEqualTo(expected);

    [Test]
    [Arguments("stable", "1.0.0", true)]
    [Arguments("stable", "1.0.0-rc.1", false)]
    [Arguments("rc", "1.0.0", true)]
    [Arguments("rc", "1.0.0-rc.1", true)]
    [Arguments("rc", "1.0.0-dev.1", false)]
    [Arguments("dev", "1.0.0-dev.1", true)]
    public async Task CoversItsKindOfReleaseAndTheMoreStableOnes(string channel, string version, bool expected) =>
        await Assert.That(UpdateChannel.Parse(channel).Covers(ReleaseVersion.Parse(version))).IsEqualTo(expected);

    [Test]
    public async Task UnknownName_IsRefused() =>
        await Assert.That(Assert.Throws<ScrivenerException>(() => UpdateChannel.Parse("nightly")).Message)
            .IsEqualTo("Unknown update channel “nightly”. Allowed: stable, rc, dev.");
}