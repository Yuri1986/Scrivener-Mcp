using System.Diagnostics;
using System.Text;

using Scrivener.Mcp.Updates.Abstractions;

namespace Scrivener.Mcp.Updates.Services;

internal sealed class ExeRunner : IExeRunner
{
    public async Task<string> RunVersionAsync(string path, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(60));
#pragma warning disable RS0030 // This class is the abstraction the ban points to (docs/decisions/0014-guardrail-checks.md).
        using var process = Process.Start(new ProcessStartInfo(path, UpdateCommand.VersionArgument)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
        })!;
#pragma warning restore RS0030
        try
        {
            // Closed input also ends a version that does not know this argument and started as a server.
            process.StandardInput.Close();
            var errors = process.StandardError.ReadToEndAsync(limit.Token);
            var output = await process.StandardOutput.ReadToEndAsync(limit.Token).ConfigureAwait(false);
            await errors.ConfigureAwait(false);
            await process.WaitForExitAsync(limit.Token).ConfigureAwait(false);
            return process.ExitCode == 0 ? output : "";
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            return "";
        }
    }
}