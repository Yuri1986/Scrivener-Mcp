using Microsoft.Extensions.Logging;

using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

using Scrivener.Core.Common.Exceptions;

namespace Scrivener.Mcp.Hosting.Services;

/// <summary>
/// Turns a refusal of a tool into its result. A refusal is an answer, not a failure: the client gets the reason, and the log gets one line
/// without it, because the reason may quote the author's project. Every other exception stays an error and is logged by the SDK.
/// </summary>
public sealed partial class ToolRefusals
{
    private readonly ILogger<ToolRefusals> _logger;

    public ToolRefusals(ILogger<ToolRefusals> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);

        _logger = logger;
    }

    /// <summary>Runs the rest of a tool call. The text of the result is the one the SDK gives an error it may show.</summary>
    public async ValueTask<CallToolResult> RunAsync(
        RequestContext<CallToolRequestParams> request, McpRequestHandler<CallToolRequestParams, CallToolResult> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(next);

        try
        {
            return await next(request, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e) when (e is ScrivenerException or IOException or UnauthorizedAccessException)
        {
            var tool = request.Params?.Name ?? "";
            var reason = e.GetType().Name;
            Refused(tool, reason);
            return new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = $"An error occurred invoking '{tool}': {e.Message}" }] };
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The tool {ToolName} refused the request ({Reason}). The client has the details.")]
    private partial void Refused(string toolName, string reason);
}