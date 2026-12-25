using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingSearchIndex;

public sealed class ForMissingOrBrokenIndex : SearchIndexTestBase
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("<truncated ę")]
    [InlineData("<Other/>")]
    public void DoesNotBlockWrite(string? content)
    {
        File.Delete(IndexPath);
        if (content is not null)
        {
            File.WriteAllText(IndexPath, content);
        }

        Assert.NotNull(Editor.SetSynopsis(Opened, TestProject.Scene2, "new").Entry);
        Assert.Equal(content, File.Exists(IndexPath) ? File.ReadAllText(IndexPath) : null);
    }
}