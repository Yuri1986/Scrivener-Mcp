using ModelContextProtocol;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Hosting.Abstractions;

namespace Scrivener.Mcp.Hosting.Services;

public sealed class ToolGuard : IToolGuard
{
    public T Run<T>(Func<T> operation)
    {
        try
        {
            return operation();
        }
        catch (Exception e) when (e is ScrivenerException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            throw new McpException(e.Message, e);
        }
    }
}