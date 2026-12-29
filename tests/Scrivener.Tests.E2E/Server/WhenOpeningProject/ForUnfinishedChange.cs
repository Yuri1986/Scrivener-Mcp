using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.E2E.Server.WhenOpeningProject;

/// <summary>
/// A write that was cut short leaves a mark next to its backup. Whoever opens the project next has to hear about it
/// before the author goes on working in Scrivener on a project that may hold half of that write.
/// </summary>
public sealed class ForUnfinishedChange : ServerTestBase
{
    private const string Warning = "The server's last write to this project was interrupted";

    [Test]
    public async Task WarnsUntilTheMarkIsGone()
    {
        await Call("open_project", new() { ["path"] = Fixture.DirectoryPath });
        var (written, failed) = await Call("set_synopsis", new() { ["document"] = TestProject.Scene1, ["text"] = "first" });
        await Assert.That(failed).IsFalse().Because(written);
        var (clean, _) = await Call("open_project", new() { ["path"] = Fixture.DirectoryPath });
        await Assert.That(clean).DoesNotContain(Warning);

        // A mark that cannot be read, as a full disk could leave it under an older version of the server.
        var folder = Path.Combine(Directory.GetDirectories(Path.Combine(Fixture.Root, "backups")).Single(), "20260101-000000-000-0badc0de");
        Directory.CreateDirectory(folder);
        var mark = Path.Combine(folder, "pending.json");
        File.WriteAllText(mark, "");

        var (marked, isError) = await Call("open_project", new() { ["path"] = Fixture.DirectoryPath });
        await Assert.That(isError).IsFalse().Because(marked);
        await Assert.That(marked).Contains(Warning);

        var (refusal, refused) = await Call("set_synopsis", new() { ["document"] = TestProject.Scene1, ["text"] = "second" });
        await Assert.That(refused).IsTrue();
        await Assert.That(refusal).Contains("The record of an unfinished change cannot be read");

        File.Delete(mark);
        var (after, _) = await Call("open_project", new() { ["path"] = Fixture.DirectoryPath });
        await Assert.That(after).DoesNotContain(Warning);
    }
}