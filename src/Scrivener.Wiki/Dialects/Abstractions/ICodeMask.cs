namespace Scrivener.Wiki.Dialects.Abstractions;

public interface ICodeMask
{
    /// <summary>Replaces code and HTML comments with spaces of the same length: syntax inside them is plain text.</summary>
    string Mask(string body);
}