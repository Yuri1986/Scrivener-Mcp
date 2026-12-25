using System.Text;
using System.Xml.Linq;

using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Rtf.Models;

namespace Scrivener.Core.Project.Services;

public sealed class CommentsParser : ICommentsParser
{
    private readonly IRtfDocumentReader _rtf;

    public CommentsParser(IRtfDocumentReader rtf)
    {
        ArgumentNullException.ThrowIfNull(rtf);

        _rtf = rtf;
    }

    public Dictionary<string, DocumentComment> Parse(XElement? container)
    {
        var result = new Dictionary<string, DocumentComment>();
        foreach (var comment in container?.Elements("Comment") ?? [])
        {
            var id = (string?)comment.Attribute("ID") ?? "";
            var text = _rtf.Read(Encoding.Latin1.GetBytes(comment.Value.TrimStart())).PlainText;
            result[id] = new DocumentComment(id, (string?)comment.Attribute("Footnote") == "Yes", text);
        }

        return result;
    }
}