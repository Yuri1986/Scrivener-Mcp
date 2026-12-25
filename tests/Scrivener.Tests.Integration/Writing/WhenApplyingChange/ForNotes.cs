using System.Text;

using Scrivener.Core.Writing.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Writing.WhenApplyingChange;

public sealed class ForNotes : ProjectWriterTestBase
{
    [Fact]
    public void CanOnlyGrow()
    {
        var path = Data(TestProject.Scene1, "notes.rtf");
        AssertDenied("appended to", () => Writer().Apply(Fixture.Open(), Request(WriteOperation.AppendNote), p => p.Write(path, Rtf)));
        AssertDenied("", () => Writer().Apply(Fixture.Open(), Request(WriteOperation.AppendNote), p => p.Write(path, null)));

        var old = Fixture.Open().ReadNotes(Fixture.Open().Find(TestProject.Scene1)).PlainText;
        Writer().Apply(Fixture.Open(), Request(WriteOperation.AppendNote), p =>
        {
            var text = Encoding.Latin1.GetString(p.Read(path)!);
            p.Write(path, Encoding.Latin1.GetBytes(text.Insert(text.LastIndexOf('}'), @"\par addition")));
        });
        Assert.Equal(old + "\naddition", Fixture.Open().ReadNotes(Fixture.Open().Find(TestProject.Scene1)).PlainText);
    }
}