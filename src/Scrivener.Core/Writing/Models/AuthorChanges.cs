namespace Scrivener.Core.Writing.Models;

/// <summary>What to do with changes the author made to a page since the server's last write.</summary>
public enum AuthorChanges
{
    /// <summary>Refuse, so that the author's changes are not lost.</summary>
    Protect,

    /// <summary>Replace them, with the author's consent.</summary>
    Overwrite,
}