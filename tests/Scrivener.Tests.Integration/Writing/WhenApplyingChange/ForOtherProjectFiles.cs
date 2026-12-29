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
}