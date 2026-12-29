using System.Text;
using System.Xml.Linq;

using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Rtf.Services;

namespace Scrivener.Core.Project.Services;

/// <summary>Reads comments and footnotes, which Scrivener stores as RTF inside XML.</summary>
public sealed class CommentsParser
{
    private readonly RtfDocumentReader _rtf;

    public CommentsParser(RtfDocumentReader rtf)
    {
        ArgumentNullException.ThrowIfNull(rtf);

        _rtf = rtf;
    }

    /// <param name="container">The element that holds the <c>Comment</c> elements; <c>null</c> gives no comments.</param>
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