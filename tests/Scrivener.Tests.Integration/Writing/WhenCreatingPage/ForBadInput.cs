using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenCreatingPage;

public sealed class ForBadInput : WritableProjectTestBase
{
    [Test]
    [Arguments("", "x", null)]
    [Arguments("a\nb", "x", null)]
    [Arguments("a\u0001", "x", null)]
    [Arguments("a", " \n", null)]
    [Arguments("a", "x\u0001", null)]
    [Arguments("a", "x", "Szkic/Rozdział 1 - Początek")]
    [Arguments("a", "x", TestProject.Scene1)]
    public async Task IsRejectedWithoutChanges(string title, string content, string? parent)
    {
        var before = State();
        Assert.Throws<ScrivenerException>(() => Pages.CreatePage(Opened, title, content, parent));
        await Assert.That(State()).IsEquivalentTo(before);
    }
}