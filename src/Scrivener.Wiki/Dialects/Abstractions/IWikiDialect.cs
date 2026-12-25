using Scrivener.Wiki.Dialects.Models;
using Scrivener.Wiki.Dialects.Services;

namespace Scrivener.Wiki.Dialects.Abstractions;

/// <summary>Syntax that depends on the wiki tool. A new dialect is a new class added to <see cref="WikiDialects"/>.</summary>
public interface IWikiDialect
{
    string Name { get; }

    /// <summary>Links to articles in the order of appearance; without embeds, web addresses and code.</summary>
    IReadOnlyList<WikiLink> FindLinks(string body);

    /// <summary>Replaces the same links that <see cref="FindLinks"/> finds. <paramref name="replace"/> gets the link and its source; <c>null</c> = no change.</summary>
    string ReplaceLinks(string body, Func<WikiLink, string, string?> replace);

    /// <summary>Replaces image embeds, on the terms of <see cref="ReplaceLinks"/>. <c>Text</c> is the caption or the size of the image.</summary>
    string ReplaceImages(string body, Func<WikiLink, string, string?> replace);

    /// <summary>Path of the embedded image; <c>null</c> when there is none.</summary>
    string? ResolveImage(WikiLink image, string fromPath, IReadOnlyList<string> images);

    /// <summary>The same link with another text.</summary>
    string WithText(string source, string text);

    /// <summary>Source of a new link to the article <paramref name="target"/>.</summary>
    string Write(string target, string text, string fromPath, IReadOnlyList<string> articles);

    /// <summary>Tags written in the content, without the <c>#</c>. Front matter tags are common to all dialects.</summary>
    IReadOnlyList<string> FindTags(string body);

    /// <summary>Path of the article the link leads to; <c>null</c> when there is none.</summary>
    string? Resolve(WikiLink link, string fromPath, IReadOnlyList<string> articles);
}