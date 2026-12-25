namespace Scrivener.Wiki.Synchronization.Models;

/// <summary>What to do with changes on the side that a pull or a push writes to.</summary>
public enum OtherSideChanges
{
    /// <summary>Refuse, so that nothing is lost.</summary>
    Protect,

    /// <summary>Discard them, with the author's consent.</summary>
    Discard,
}