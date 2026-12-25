namespace Scrivener.Core.Common.Exceptions;

/// <summary>Error with a message meant for the user (e.g. access refused, document not found).</summary>
public sealed class ScrivenerException : Exception
{
    public ScrivenerException() { }

    public ScrivenerException(string message) : base(message) { }

    public ScrivenerException(string message, Exception innerException) : base(message, innerException) { }
}