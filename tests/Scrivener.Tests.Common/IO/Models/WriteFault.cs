namespace Scrivener.Tests.Common.IO.Models;

/// <summary>How a <see cref="Services.FaultyWriter"/> breaks a write.</summary>
public enum WriteFault
{
    /// <summary>The failing write throws; the next ones work again.</summary>
    Throws,

    /// <summary>The failing write succeeds silently with wrong content.</summary>
    WritesWrongContent,

    /// <summary>The failing write and everything after it throws, deletes included, so a rollback fails too.</summary>
    KeepsThrowing,
}