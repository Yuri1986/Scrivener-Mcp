using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForConcurrentServer : ProjectWriterTestBase
{
    [Test]
    public async Task IsRefused()
    {
        string? refusal = null;

        Writer().Apply(Fixture.Open(), Request(WriteOperation.SetSynopsis), p =>
        {
            refusal = Assert.Throws<ScrivenerException>(() => SetSynopsis(Writer(), "x")).Message;
            p.Write(Data(TestProject.Scene1, "synopsis.txt"), Rtf);
        });

        await Assert.That(refusal).Contains("Another server process");
    }
}