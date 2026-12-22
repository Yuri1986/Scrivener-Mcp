namespace Scrivener.Mcp.Hosting;

public static class Paging
{
    /// <summary>Zwraca stronę tekstu, tnąc na granicy wiersza, jeśli to możliwe. Dłuższe wyniki mają stopkę z numerem strony.</summary>
    public static string Page(string text, int page, int maxChars)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxChars, 200);
        var pages = Split(text, maxChars);
        if (page < 1 || page > pages.Count)
        {
            throw new ArgumentException($"Nie ma strony {page}. Liczba stron: {pages.Count}.");
        }

        var content = text[pages[page - 1]];
        return pages.Count == 1
            ? content
            : $"{content.TrimEnd()}\n\n---\nStrona {page} z {pages.Count}." + (page < pages.Count ? $" Dalszy ciąg: page={page + 1}." : "");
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
