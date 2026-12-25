namespace Scrivener.Mcp.Hosting.Abstractions;

/// <summary>Splits long tool results into pages (<c>MaxResultChars</c>).</summary>
public interface IPager
{
    /// <summary>Returns a page of text, cut at a line boundary if possible. Longer results have a footer with the page number.</summary>
    string Page(string text, int page, int maxChars);
}