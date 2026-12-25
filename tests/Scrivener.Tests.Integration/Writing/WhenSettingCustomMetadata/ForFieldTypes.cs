using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Writing.WhenSettingCustomMetadata;

public sealed class ForFieldTypes : ProjectEditorTestBase
{
    [Test]
    [Arguments("Miejsce", "New & old", "New &amp; old", "New & old")]
    [Arguments("Pora dnia", "ZMIERZCH", "3", "zmierzch")]
    [Arguments("Gotowe", "yes", "Yes", "Yes")]
    [Arguments("data akcji", "2024-03-12", "2024-03-12 00:00:00 ", "2024-03-12")]
    public async Task StoresScrivenersFormat(string field, string value, string raw, string shown)
    {
        Editor.SetCustomMetadata(Opened, TestProject.Scene3A, field, value);

        await Assert.That(File.ReadAllText(Fixture.ScrivxPath)).Contains($"<Value>{raw}");
        await Assert.That(Opened.Definitions.CustomMetadataOf(Opened.Find(TestProject.Scene3A))[field]).IsEqualTo(shown);

        Editor.SetCustomMetadata(Opened, TestProject.Scene3A, field, "");
        await Assert.That(Opened.Find(TestProject.Scene3A).CustomMetadata).IsEmpty();
    }

    [Test]
    public async Task KeepsFieldOrderAndRejectsBadValues()
    {
        Editor.SetCustomMetadata(Opened, TestProject.Scene1, "Gotowe", "no");
        Editor.SetCustomMetadata(Opened, TestProject.Scene1, "Gotowe", "tak");
        await Assert.That(Opened.Find(TestProject.Scene1).CustomMetadata.Keys).IsEquivalentTo(["dataakcji", "gotowe", "miejsce", "poradnia"], CollectionOrdering.Matching);

        foreach (var (field, value) in new (string Field, string Value)[] { ("Pora dnia", "północ"), ("Gotowe", "maybe ż"), ("Data akcji", "12.03.2024"), ("Miejsce", "a\nb"), ("Missing", "x") })
        {
            Assert.Throws<ScrivenerException>(() => Editor.SetCustomMetadata(Opened, TestProject.Scene1, field, value));
        }
    }
}