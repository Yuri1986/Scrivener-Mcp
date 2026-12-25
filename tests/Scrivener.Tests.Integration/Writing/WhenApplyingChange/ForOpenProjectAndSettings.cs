using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForOpenProjectAndSettings : ProjectWriterTestBase
{
    [Fact]
    public void ClosedProjectAndAllowWrites_AreRequired()
    {
        AssertDenied("AllowWrites", () => SetSynopsis(Writer(allowWrites: false), "x"));

        var userLock = Path.Combine(Fixture.DirectoryPath, "Files", "user.lock");
        File.WriteAllText(userLock, "[General]");
        AssertDenied("open in Scrivener", () => SetSynopsis(Writer(running: true), "x"));
        AssertDenied("user.lock", () => SetSynopsis(Writer(), "x"));
        AssertDenied("user.lock", () => Writer().UndoLast(Fixture.Open()));
        File.Delete(userLock);

        var version = Path.Combine(Fixture.DirectoryPath, "Files", "version.txt");
        File.WriteAllText(version, "24");
        AssertDenied("version", () => SetSynopsis(Writer(), "x"));
        File.WriteAllText(version, "23");

        Assert.Contains("BackupDirectory", Assert.Throws<ScrivenerException>(
            () => SetSynopsis(Writer(backups: Path.Combine(Fixture.DirectoryPath, "backups")), "x")).Message, StringComparison.Ordinal);
        Assert.NotNull(SetSynopsis(Writer(running: true), "x"));
    }

    [Fact]
    public void ProjectOpenedDuringOperation_StopsBeforeFirstByte() => AssertDenied("user.lock", () =>
    {
        var userLock = Path.Combine(Fixture.DirectoryPath, "Files", "user.lock");
        try
        {
            Writer().Apply(Fixture.Open(), Request(WriteOperation.SetSynopsis), p =>
            {
                p.Write(Data(TestProject.Scene1, "synopsis.txt"), Rtf);
                File.WriteAllText(userLock, "[General]");
            });
        }
        finally
        {
            File.Delete(userLock);
        }
    });
}