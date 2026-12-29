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
    public async Task IsRefusedForEveryOperation(WriteOperation operation)
    {
        foreach (var content in new[] { Rtf, null })
        {
            await AssertDenied("in the manuscript", () => Writer().Apply(
                Fixture.Open(), Request(operation), p => p.Write(Data(TestProject.Scene1, "content.rtf"), content)));
        }
    }

    /// <summary>With the setting on, every operation but one is still refused, and that one may not replace the file or delete it.</summary>
    [Test]
    [MethodDataSource(typeof(ProjectWriterTestBase), nameof(AllOperations))]
    public async Task IsRefusedForEveryOperationAlsoWithManuscriptEditsAllowed(WriteOperation operation)
    {
        foreach (var content in new[] { Rtf, null })
        {
            await AssertDenied("in the manuscript", () => Allowed().Apply(
                Fixture.Open(), Request(operation), p => p.Write(Data(TestProject.Scene1, "content.rtf"), content)));
        }
    }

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

    private ProjectWriter Allowed() => new TestServices(Fixture.ManuscriptOptions()).Get<ProjectWriter>();
}