using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForOtherProjectFiles : ProjectWriterTestBase
{
    [Test]
    [MethodDataSource(typeof(ProjectWriterTestBase), nameof(AllOperations))]
    public async Task AreRefusedForEveryOperation(WriteOperation operation)
    {
        string[] paths =
        [
            Data(TestProject.Scene1, "content.comments"), Data(TestProject.Scene1, "content.RTF"), Data(TestProject.Scene1, "../x.txt"),
            Data(Page, "content.rtf"), "Files/user.lock", "Files/search.indexes", "Files/binder.autosave", "../beside.txt", "Other.scrivx",
        ];
        foreach (var path in paths)
        {
            await AssertDenied("", () => Writer().Apply(Fixture.Open(), Request(operation), p => p.Write(path, Rtf)));
        }

        await Assert.That(File.Exists(Path.Combine(Fixture.Root, "beside.txt"))).IsFalse();
    }
}