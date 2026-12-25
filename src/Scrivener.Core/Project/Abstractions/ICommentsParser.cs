using System.Xml.Linq;

using Scrivener.Core.Rtf.Models;

namespace Scrivener.Core.Project.Abstractions;

/// <summary>Reads comments and footnotes, which Scrivener stores as RTF inside XML.</summary>
public interface ICommentsParser
{
    /// <param name="container">The element that holds the <c>Comment</c> elements; <c>null</c> gives no comments.</param>
    Dictionary<string, DocumentComment> Parse(XElement? container);
}