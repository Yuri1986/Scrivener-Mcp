using System.Xml.Linq;

using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForBinderChanges : ProjectWriterTestBase
{
    [Test]
    [Arguments("title", "title, type or inclusion in compile")]
    [Arguments("type", "title, type or inclusion in compile")]
    [Arguments("compile", "title, type or inclusion in compile")]
    [Arguments("removal", "does not move or delete binder items")]
    [Arguments("move", "does not move or delete binder items")]
    [Arguments("order", "does not move or delete binder items")]
    [Arguments("new in Draft", "new items may be created only in the folder")]
    [Arguments("new at the top level", "new items may be created only in the folder")]
    [Arguments("new folder posing as Draft", "new items may be created only in the folder")]
    [Arguments("new item of another type in Claude Folder", "new items may be created only in the folder")]
    [Arguments("new item whose identifier is no UUID", "new items may be created only in the folder")]
    [Arguments("duplicate", "is duplicated in the binder")]
    [Arguments("definition", "does not delete or change existing labels, statuses, keywords and custom fields")]
    [Arguments("scene moved to Claude Folder", "new items may be created only in the folder")]
    [Arguments("identifier", "the project identifier would change")]
    public async Task RefusesForbiddenOnes(string change, string expected)
    {
        foreach (var operation in Enum.GetValues<WriteOperation>())
        {
            await AssertDenied(expected, () => Writer().Apply(Fixture.Open(), Request(operation), p => EditBinder(p, Edit)));
        }

        void Edit(XDocument xml)
        {
            var binder = xml.Root!.Element("Binder")!;
            var scene = Find(xml, TestProject.Scene1);
            var draft = binder.Elements().First();
            switch (change)
            {
                case "title": scene.Element("Title")!.Value = "Other"; break;
                case "type": draft.Attribute("Type")!.Value = "Folder"; break;
                case "compile": scene.Descendants("IncludeInCompile").First().Remove(); break;
                case "removal": scene.Remove(); break;
                case "move": scene.Remove(); draft.Element("Children")!.Add(scene); break;
                case "order": draft.Remove(); binder.Add(draft); break;
                case "new in Draft": draft.Element("Children")!.Add(Item(Page, "Text", "New")); break;
                case "new at the top level": binder.Add(Item(Page, "Text", "New")); break;
                case "new folder posing as Draft": binder.Add(Item(Page, "DraftFolder", "Claude Folder")); break;
                case "new item of another type in Claude Folder": binder.Add(Item(Inbox, "Folder", "Claude Folder", Item(Page, "DraftFolder", "New"))); break;
                case "new item whose identifier is no UUID": binder.Add(Item(Inbox, "Folder", "Claude Folder", Item("new-page", "Text", "New"))); break;
                case "duplicate": binder.Add(Item(TestProject.Scene1, "Folder", "Claude Folder")); break;
                case "definition": xml.Descendants("Keyword").First().Remove(); break;
                case "scene moved to Claude Folder": scene.Remove(); binder.Add(Item(Inbox, "Folder", "Claude Folder", scene)); break;
                case "identifier": xml.Root!.Attribute("Identifier")!.Value = "00000000-0000-4000-8000-000000000000"; break;
            }
        }
    }

    /// <summary>Only <c>set_metadata</c> changes a label; under every other operation the same edit of the binder is a refusal.</summary>
    [Test]
    [MethodDataSource(nameof(AllButSetMetadata))]
    public async Task LabelChange_IsRefusedForEveryOperationButSetMetadata(WriteOperation operation) => await AssertDenied(
        "may not change metadata",
        () => Writer().Apply(Fixture.Open(), Request(operation), p => EditBinder(p, xml => Find(xml, TestProject.Scene1).Descendants("LabelID").First().Value = "1")));

    public static IEnumerable<WriteOperation> AllButSetMetadata() => AllOperations().Where(o => o != WriteOperation.SetMetadata);
}