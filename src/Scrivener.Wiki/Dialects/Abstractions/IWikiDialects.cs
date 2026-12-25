namespace Scrivener.Wiki.Dialects.Abstractions;

/// <summary>The dialects the server knows.</summary>
public interface IWikiDialects
{
    /// <summary>Plain Markdown: the dialect that reads any wiki.</summary>
    IWikiDialect Plain { get; }

    /// <summary>The dialect with this name. An unknown name is refused with the list of the available ones.</summary>
    IWikiDialect Named(string name);
}