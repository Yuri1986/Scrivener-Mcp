using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenCreatingPage;

public sealed class ForBadInput : WritableProjectTestBase
{
    [Theory]
    [InlineData("", "x", null)]
    [InlineData("a\nb", "x", null)]
    [InlineData("a\u0001", "x", null)]
    [InlineData("a", " \n", null)]
    [InlineData("a", "x\u0001", null)]
    [InlineData("a", "x", "Szkic/Rozdział 1 - Początek")]
    [InlineData("a", "x", TestProject.Scene1)]
    public void IsRejectedWithoutChanges(string title, string content, string? parent)
    {
        var before = State();
        Assert.Throws<ScrivenerException>(() => Pages.CreatePage(Opened, title, content, parent));
        Assert.Equal(before, State());
    }
}