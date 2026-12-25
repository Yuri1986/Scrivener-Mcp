using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForConcurrentServer : ProjectWriterTestBase
{
    [Fact]
    public void IsRefused() => Writer().Apply(Fixture.Open(), Request(WriteOperation.SetSynopsis), p =>
    {
        Assert.Contains("Another server process", Assert.Throws<ScrivenerException>(() => SetSynopsis(Writer(), "x")).Message, StringComparison.Ordinal);
        p.Write(Data(TestProject.Scene1, "synopsis.txt"), Rtf);
    });
}