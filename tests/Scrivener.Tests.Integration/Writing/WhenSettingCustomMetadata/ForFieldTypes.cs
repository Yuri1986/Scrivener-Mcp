using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenSettingCustomMetadata;

public sealed class ForFieldTypes : ProjectEditorTestBase
{
    [Theory]
    [InlineData("Miejsce", "New & old", "New &amp; old", "New & old")]
    [InlineData("Pora dnia", "ZMIERZCH", "3", "zmierzch")]
    [InlineData("Gotowe", "yes", "Yes", "Yes")]
    [InlineData("data akcji", "2024-03-12", "2024-03-12 00:00:00 ", "2024-03-12")]
    public void StoresScrivenersFormat(string field, string value, string raw, string shown)
    {
        Editor.SetCustomMetadata(Opened, TestProject.Scene3A, field, value);

        Assert.Contains($"<Value>{raw}", File.ReadAllText(Fixture.ScrivxPath), StringComparison.Ordinal);
        Assert.Equal(shown, Opened.Definitions.CustomMetadataOf(Opened.Find(TestProject.Scene3A))[field]);

        Editor.SetCustomMetadata(Opened, TestProject.Scene3A, field, "");
        Assert.Empty(Opened.Find(TestProject.Scene3A).CustomMetadata);
    }

    [Fact]
    public void KeepsFieldOrderAndRejectsBadValues()
    {
        Editor.SetCustomMetadata(Opened, TestProject.Scene1, "Gotowe", "no");
        Editor.SetCustomMetadata(Opened, TestProject.Scene1, "Gotowe", "tak");
        Assert.Equal(["dataakcji", "gotowe", "miejsce", "poradnia"], Opened.Find(TestProject.Scene1).CustomMetadata.Keys);

        Assert.All(
            new (string Field, string Value)[] { ("Pora dnia", "północ"), ("Gotowe", "maybe ż"), ("Data akcji", "12.03.2024"), ("Miejsce", "a\nb"), ("Missing", "x") },
            c => Assert.Throws<ScrivenerException>(() => Editor.SetCustomMetadata(Opened, TestProject.Scene1, c.Field, c.Value)));
    }
}