using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

/// <summary>Inviolable rule 5: a write needs a closed project and AllowWrites.</summary>
public sealed class ForOpenProjectAndSettings : ProjectWriterTestBase
{
    private string UserLock => Path.Combine(Fixture.DirectoryPath, "Files", "user.lock");

    [Test]
    public async Task WritesTurnedOff_IsRefused() => await AssertDenied("AllowWrites", () => SetSynopsis(Writer(allowWrites: false), "x"));

    [Test]
    public async Task ProjectOpenInScrivener_IsRefused()
    {
        File.WriteAllText(UserLock, "[General]");

        await AssertDenied("open in Scrivener", () => SetSynopsis(Writer(running: true), "x"));
    }

    /// <summary>The lock stays after a crash of Scrivener; the server never removes it.</summary>
    [Test]
    public async Task LockLeftWithoutScrivener_IsRefusedForWriteAndUndo()
    {
        File.WriteAllText(UserLock, "[General]");

        await AssertDenied("user.lock", () => SetSynopsis(Writer(), "x"));
        await AssertDenied("user.lock", () => Writer().UndoLast(Fixture.Open()));
        await Assert.That(File.Exists(UserLock)).IsTrue();
    }

    [Test]
    public async Task ScrivenerRunningWithAnotherProject_IsAllowed() => await Assert.That(SetSynopsis(Writer(running: true), "x")).IsNotNull();

    [Test]
    public async Task UnknownFormatVersion_IsRefused()
    {
        File.WriteAllText(Path.Combine(Fixture.DirectoryPath, "Files", "version.txt"), "24");

        await AssertDenied("version", () => SetSynopsis(Writer(), "x"));
    }

    [Test]
    public async Task BackupsInsideTheProject_AreRefused() => await Assert.That(Assert.Throws<ScrivenerException>(
        () => SetSynopsis(Writer(backups: Path.Combine(Fixture.DirectoryPath, "backups")), "x")).Message).Contains("BackupDirectory");

    [Test]
    public async Task BackupsUnderRelativePath_AreRefused()
    {
        var before = State();

        var message = Assert.Throws<ScrivenerException>(() => SetSynopsis(Writer(backups: "relative backups"), "x")).Message;

        await Assert.That(message).Contains("not a full path");
        await Assert.That(State()).IsEquivalentTo(before);
    }

    [Test]
    public async Task ProjectOpenedDuringOperation_StopsBeforeFirstByte() => await AssertDenied("user.lock", () =>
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