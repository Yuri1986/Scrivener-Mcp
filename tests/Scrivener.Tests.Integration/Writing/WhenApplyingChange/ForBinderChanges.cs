using System.Xml.Linq;

using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForBinderChanges : ProjectWriterTestBase
{
    [Theory]
    [InlineData("title")]
    [InlineData("type")]
    [InlineData("compile")]
    [InlineData("removal")]
    [InlineData("move")]
    [InlineData("order")]
    [InlineData("new in Draft")]
    [InlineData("new at the top level")]
    [InlineData("new folder posing as Draft")]
    [InlineData("duplicate")]
    [InlineData("definition")]
    [InlineData("scene moved to Claude Folder")]
    public void RefusesForbiddenOnes(string change)
    {
        foreach (var operation in Enum.GetValues<WriteOperation>())
        {
            AssertDenied("", () => Writer().Apply(Fixture.Open(), Request(operation), p => EditBinder(p, Edit)));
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
                case "duplicate": binder.Add(Item(TestProject.Scene1, "Folder", "Claude Folder")); break;
                case "definition": xml.Descendants("Keyword").First().Remove(); break;
                case "scene moved to Claude Folder": scene.Remove(); binder.Add(Item(Inbox, "Folder", "Claude Folder", scene)); break;
            }
        }
    }
}