using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForDraftContent : ProjectWriterTestBase
{
    [Theory]
    [MemberData(nameof(AllOperations))]
    public void IsRefusedForEveryOperation(WriteOperation operation)
    {
        foreach (var content in new[] { Rtf, null })
        {
            AssertDenied("in the manuscript", () => Writer().Apply(
                Fixture.Open(), Request(operation), p => p.Write(Data(TestProject.Scene1, "content.rtf"), content)));
        }
    }
}