using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Unit.Rtf;

public abstract class RtfEditingTestBase : RtfReadingTestBase
{
    /// <summary>Edits a document with this body and returns the new body.</summary>
    protected static string Edit(string body, string find, string replace)
    {
        var rtf = Encoding.Latin1.GetBytes(Header + body + "}");
        var edited = Encoding.Latin1.GetString(TestParts.TextEditor.Replace(rtf, find, replace) ?? rtf);
        return edited[Header.Length..^1];
    }

    protected static string Refusal(string body, string find, string replace) => Assert.Throws<ScrivenerException>(() => Edit(body, find, replace)).Message;
}