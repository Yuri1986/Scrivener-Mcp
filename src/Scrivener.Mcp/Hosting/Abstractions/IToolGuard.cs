namespace Scrivener.Mcp.Hosting.Abstractions;

public interface IToolGuard
{
    /// <summary>Turns known errors into messages visible to Claude. The SDK hides the text of other exceptions.</summary>
    T Run<T>(Func<T> operation);
}