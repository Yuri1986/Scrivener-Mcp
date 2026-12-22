namespace Scrivener.Core;

/// <summary>Błąd z komunikatem przeznaczonym dla użytkownika (np. odmowa dostępu, brak dokumentu).</summary>
public sealed class ScrivenerException : Exception
{
    public ScrivenerException() { }

    public ScrivenerException(string message) : base(message) { }

    public ScrivenerException(string message, Exception innerException) : base(message, innerException) { }
}
