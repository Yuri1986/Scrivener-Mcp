using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Scrivener.Mcp.Updates.Services;

/// <summary>Adds the news of a new version to the result of a tool call, once after each check.</summary>
internal sealed class UpdateNotices
{
    private readonly UpdateMonitor _monitor;

    public UpdateNotices(UpdateMonitor monitor)
    {
        ArgumentNullException.ThrowIfNull(monitor);

        _monitor = monitor;
    }

    /// <summary>Runs the rest of a tool call and appends the news to what it returned.</summary>
    public async ValueTask<CallToolResult> RunAsync(
        RequestContext<CallToolRequestParams> request, McpRequestHandler<CallToolRequestParams, CallToolResult> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(next);

        var result = await next(request, cancellationToken).ConfigureAwait(false);
        if (_monitor.TakeNotice() is { } notice)
        {
            result.Content.Add(new TextContentBlock { Text = notice });
        }

        return result;
    }
}