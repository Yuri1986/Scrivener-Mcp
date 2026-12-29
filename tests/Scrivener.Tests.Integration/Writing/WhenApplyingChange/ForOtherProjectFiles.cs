using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForOtherProjectFiles : ProjectWriterTestBase
{
    [Test]
    [MethodDataSource(typeof(ProjectWriterTestBase), nameof(AllOperations))]
    public async Task AreRefusedForEveryOperation(WriteOperation operation)
    {
        (string Path, string Expected)[] cases =
        [
            (Data(TestProject.Scene1, "content.comments"), "may not change the file"),
            (Data(TestProject.Scene1, "content.RTF"), "does not write the file"),
            (Data(TestProject.Scene1, "../x.txt"), "does not write the file"),
            (Data(Page, "content.rtf"), "is not in the binder"),
            ("Files/user.lock", "does not write the file"),
            ("Files/search.indexes", "does not write the file"),
            ("Files/binder.autosave", "does not write the file"),
            ("../beside.txt", "does not write the file"),
            ("Other.scrivx", "does not write the file"),
        ];
        foreach (var (path, expected) in cases)
        {
            await AssertDenied(expected, () => Writer().Apply(Fixture.Open(), Request(operation), p => p.Write(path, Rtf)));
        }

        await Assert.That(File.Exists(Path.Combine(Fixture.Root, "beside.txt"))).IsFalse();
    }

    /// <summary>The checksum file follows from the other files of a change. No operation gives it content of its own.</summary>
    [Test]
    [Arguments("an entry of its own")]
    [Arguments("an entry of its own next to a real change")]
    [Arguments("deleted")]
    public async Task ChecksumsOfOtherContent_AreRefused(string change)
    {
        const string checksums = "Files/Data/docs.checksum";

        await AssertDenied("may only get the checksums of the files this change writes", () => Writer().Apply(Fixture.Open(), Request(WriteOperation.SetSynopsis), plan =>
        {
            byte[] added = [.. plan.Read(checksums)!, .. "FFFFFFFF-0000-0000-0000-000000000000/content.rtf=00\n"u8];
            switch (change)
            {
                case "an entry of its own":
                    plan.Write(checksums, added);
                    break;
                case "an entry of its own next to a real change":
                    plan.Write(Data(TestProject.Scene1, "synopsis.txt"), Rtf);
                    plan.Write(checksums, added);
                    break;
                case "deleted":
                    plan.Write(checksums, null);
                    break;
            }
        }));
    }
}