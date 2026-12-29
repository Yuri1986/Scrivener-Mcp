using Scrivener.Tests.Common.Project.Services;
using Scrivener.Tests.Common.Time.Services;

namespace Scrivener.Tests.Integration.Writing.WhenSettingCustomMetadata;

public sealed class ForDateField : WritableProjectTestBase
{
    public ForDateField()
        : base(new ZoneClock())
    {
    }

    /// <summary>The time zone comes from the clock the server was given, like every other date it writes, not from the computer.</summary>
    [Test]
    public async Task IsMidnightInTheTimeZoneOfTheClock()
    {
        Editor.SetCustomMetadata(Opened, TestProject.Scene3A, "data akcji", "2024-03-12");

        await Assert.That(File.ReadAllText(Fixture.ScrivxPath)).Contains("<Value>2024-03-12 00:00:00 +0530</Value>");
    }
}