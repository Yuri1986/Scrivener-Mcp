using Scrivener.Core.Common.Exceptions;

namespace Scrivener.Mcp.Hosting.Services;

/// <summary>Splits long tool results into pages.</summary>
public sealed class Pager
{
    /// <summary>Returns a page of text, cut at a line boundary if possible. Longer results have a footer with the page number.</summary>
    public string Page(string text, int page, int maxChars)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxChars, 200);
        var pages = Split(text, maxChars);
        if (page < 1 || page > pages.Count)
        {
            throw new ScrivenerException($"There is no page {page}. Number of pages: {pages.Count}.");
        }

        var content = text[pages[page - 1]];
        return pages.Count == 1
            ? content
            : $"{content.TrimEnd()}\n\n---\nPage {page} of {pages.Count}." + (page < pages.Count ? $" Continued: page={page + 1}." : "");
    }

    private static List<Range> Split(string text, int maxChars)
    {
        var pages = new List<Range>();
        var start = 0;
        while (text.Length - start > maxChars)
        {
            var end = text.LastIndexOf('\n', start + maxChars - 1, maxChars / 2) + 1;
            if (end <= start)
            {
                end = start + maxChars;
                if (char.IsHighSurrogate(text[end - 1]))
                {
                    end--;
                }
            }

            pages.Add(start..end);
            start = end;
        }

        pages.Add(start..text.Length);
        return pages;
    }
}