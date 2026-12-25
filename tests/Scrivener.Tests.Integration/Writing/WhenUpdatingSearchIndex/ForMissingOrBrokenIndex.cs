using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenUpdatingSearchIndex;

public sealed class ForMissingOrBrokenIndex : SearchIndexTestBase
{
    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("<truncated ę")]
    [Arguments("<Other/>")]
    public async Task DoesNotBlockWrite(string? content)
    {
        File.Delete(IndexPath);
        if (content is not null)
        {
            File.WriteAllText(IndexPath, content);
        }

        await Assert.That(Editor.SetSynopsis(Opened, TestProject.Scene2, "new").Entry).IsNotNull();
        await Assert.That(File.Exists(IndexPath) ? File.ReadAllText(IndexPath) : null).IsEqualTo(content);
    }
}