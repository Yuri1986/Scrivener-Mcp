using System.Text;

using Scrivener.Core.Writing.Models;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForDraftContent : ProjectWriterTestBase
{
    [Test]
    [MethodDataSource(typeof(ProjectWriterTestBase), nameof(AllOperations))]
    public async Task Replacement_IsRefusedForEveryOperation(WriteOperation operation) => await AssertDenied(
        WithoutSetting(operation), () => Writer().Apply(Fixture.Open(), Request(operation), p => p.Write(Data(TestProject.Scene1, "content.rtf"), Rtf)));

    [Test]
    [MethodDataSource(typeof(ProjectWriterTestBase), nameof(AllOperations))]
    public async Task Deletion_IsRefusedForEveryOperation(WriteOperation operation) => await AssertDenied(
        WithoutSetting(operation), () => Writer().Apply(Fixture.Open(), Request(operation), p => p.Write(Data(TestProject.Scene1, "content.rtf"), null)));

    /// <summary>
    /// A damaged binder, in which the Draft folder lies inside an ordinary folder. Scrivener writes no such binder,
    /// but what is in a Draft folder is the manuscript wherever that folder is.
    /// </summary>
    [Test]
    [MethodDataSource(typeof(ProjectWriterTestBase), nameof(AllOperations))]
    public async Task InDraftFolderBelowTopLevel_IsRefusedForEveryOperation(WriteOperation operation)
    {
        const string root = "UUID=\"3E8A7EDB-9087-406C-AF92-7E30463D81F8\" Type=\"";
        const string chapter = "UUID=\"529583E5-D252-47DD-BAA3-0725B4426C7E\" Type=\"";
        var binder = File.ReadAllText(Fixture.ScrivxPath);
        await Assert.That(binder).Contains(root + "DraftFolder\"");
        await Assert.That(binder).Contains(chapter + "Folder\"");
        File.WriteAllText(Fixture.ScrivxPath, binder.Replace(root + "DraftFolder\"", root + "Folder\"", StringComparison.Ordinal)
            .Replace(chapter + "Folder\"", chapter + "DraftFolder\"", StringComparison.Ordinal));

        await AssertDenied(
            WithoutSetting(operation), () => Writer().Apply(Fixture.Open(), Request(operation), p => p.Write(Data(TestProject.Scene1, "content.rtf"), Rtf)));
    }

    /// <summary>With the setting on, every operation but one is still refused, and that one may not replace the file.</summary>
    [Test]
    [MethodDataSource(typeof(ProjectWriterTestBase), nameof(AllOperations))]
    public async Task Replacement_IsRefusedForEveryOperationAlsoWithManuscriptEditsAllowed(WriteOperation operation) => await AssertDenied(
        WithSetting(operation), () => Allowed().Apply(Fixture.Open(), Request(operation), p => p.Write(Data(TestProject.Scene1, "content.rtf"), Rtf)));

    /// <summary>With the setting on, every operation but one is still refused, and that one may not delete the file.</summary>
    [Test]
    [MethodDataSource(typeof(ProjectWriterTestBase), nameof(AllOperations))]
    public async Task Deletion_IsRefusedForEveryOperationAlsoWithManuscriptEditsAllowed(WriteOperation operation) => await AssertDenied(
        WithSetting(operation), () => Allowed().Apply(Fixture.Open(), Request(operation), p => p.Write(Data(TestProject.Scene1, "content.rtf"), null)));

    /// <summary>The one operation of the manuscript changes the text of documents that exist. It does not add a document to the manuscript.</summary>
    [Test]
    public async Task NewDocumentInManuscript_IsRefused() => await AssertDenied(
        "where only the text of existing documents may change",
        () => Allowed().Apply(Fixture.Open(), Request(WriteOperation.EditManuscript, Page), p =>
        {
            EditBinder(p, xml => xml.Root!.Element("Binder")!.Elements().First().Element("Children")!.Add(Item(Page, "Text", "New")));
            p.Write(Data(Page, "content.rtf"), Rtf);
        }));

    [Test]
    [Arguments("content.styles", "only the text of existing documents")]
    [Arguments("content.comments", "may not change the file")]
    [Arguments("synopsis.txt", "may not change the file")]
    [Arguments("notes.rtf", "may not change the file")]
    public async Task EditOfOtherFileOfTheDocument_IsRefused(string file, string expected) => await AssertDenied(expected, () => Allowed().Apply(
        Fixture.Open(), Request(WriteOperation.EditManuscript), p => p.Write(Data(TestProject.Scene1, file), Rtf)));

    [Test]
    public async Task EditThatChangesFormatting_IsRefused() => await AssertDenied("beyond its text", () => Allowed().Apply(
        Fixture.Open(), Request(WriteOperation.EditManuscript), p => Change(p, @"\b1", @"\b0")));

    [Test]
    public async Task EditThatChangesOnlyText_IsAllowed() => await Assert.That(Allowed().Apply(
        Fixture.Open(), Request(WriteOperation.EditManuscript), p => Change(p, "Ala", "Ola"))).IsNotNull();

    private static void Change(ChangePlan plan, string from, string to)
    {
        var path = Data(TestProject.Scene1, "content.rtf");
        plan.Write(path, Encoding.Latin1.GetBytes(Encoding.Latin1.GetString(plan.Read(path)!).Replace(from, to, StringComparison.Ordinal)));
    }

    /// <summary>The refusal without the setting: the operation of the manuscript names the setting, every other one says it never changes this content.</summary>
    private static string WithoutSetting(WriteOperation operation) =>
        operation == WriteOperation.EditManuscript ? "AllowManuscriptEdits=false" : "whose content this operation never changes";

    /// <summary>The refusal with the setting: the operation of the manuscript may change the text only, every other one still nothing.</summary>
    private static string WithSetting(WriteOperation operation) =>
        operation == WriteOperation.EditManuscript ? "this change would reach beyond its text" : "whose content this operation never changes";

    private ProjectWriter Allowed() => new TestServices(Fixture.ManuscriptOptions()).Get<ProjectWriter>();
}