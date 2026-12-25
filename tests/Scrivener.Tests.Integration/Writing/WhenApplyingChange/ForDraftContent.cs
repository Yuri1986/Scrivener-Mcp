using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForDraftContent : ProjectWriterTestBase
{
    [Test]
    [MethodDataSource(typeof(ProjectWriterTestBase), nameof(AllOperations))]
    public async Task IsRefusedForEveryOperation(WriteOperation operation)
    {
        foreach (var content in new[] { Rtf, null })
        {
            await AssertDenied("in the manuscript", () => Writer().Apply(
                Fixture.Open(), Request(operation), p => p.Write(Data(TestProject.Scene1, "content.rtf"), content)));
        }
    }
}