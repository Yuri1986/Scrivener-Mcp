using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

/// <summary>Inviolable rule 5: a write needs a closed project and AllowWrites.</summary>
public sealed class ForOpenProjectAndSettings : ProjectWriterTestBase
{
    private string UserLock => Path.Combine(Fixture.DirectoryPath, "Files", "user.lock");

    [Fact]
    public void WritesTurnedOff_IsRefused() => AssertDenied("AllowWrites", () => SetSynopsis(Writer(allowWrites: false), "x"));

    [Fact]
    public void ProjectOpenInScrivener_IsRefused()
    {
        File.WriteAllText(UserLock, "[General]");

        AssertDenied("open in Scrivener", () => SetSynopsis(Writer(running: true), "x"));
    }

    /// <summary>The lock stays after a crash of Scrivener; the server never removes it.</summary>
    [Fact]
    public void LockLeftWithoutScrivener_IsRefusedForWriteAndUndo()
    {
        File.WriteAllText(UserLock, "[General]");

        AssertDenied("user.lock", () => SetSynopsis(Writer(), "x"));
        AssertDenied("user.lock", () => Writer().UndoLast(Fixture.Open()));
        Assert.True(File.Exists(UserLock));
    }

    [Fact]
    public void ScrivenerRunningWithAnotherProject_IsAllowed() => Assert.NotNull(SetSynopsis(Writer(running: true), "x"));

    [Fact]
    public void UnknownFormatVersion_IsRefused()
    {
        File.WriteAllText(Path.Combine(Fixture.DirectoryPath, "Files", "version.txt"), "24");

        AssertDenied("version", () => SetSynopsis(Writer(), "x"));
    }

    [Fact]
    public void BackupsInsideTheProject_AreRefused() => Assert.Contains("BackupDirectory", Assert.Throws<ScrivenerException>(
        () => SetSynopsis(Writer(backups: Path.Combine(Fixture.DirectoryPath, "backups")), "x")).Message, StringComparison.Ordinal);

    [Fact]
    public void ProjectOpenedDuringOperation_StopsBeforeFirstByte() => AssertDenied("user.lock", () =>
    {
        try
        {
            Writer().Apply(Fixture.Open(), Request(WriteOperation.SetSynopsis), p =>
            {
                p.Write(Data(TestProject.Scene1, "synopsis.txt"), Rtf);
                File.WriteAllText(UserLock, "[General]");
            });
        }
        finally
        {
            File.Delete(UserLock);
        }
    });
}