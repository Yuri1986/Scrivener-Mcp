using System.Text;

using ModelContextProtocol.Protocol;

using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.E2E.Server;

namespace Scrivener.Tests.E2E.PublishedExe.WhenReplacingTheRunningExe;

public sealed class ForRollback : ServerTestBase
{
    /// <summary>
    /// Replaces the published exe under a running server. The server must keep responding although another file has its name:
    /// without loading the libraries in advance it crashed on the first new tool.
    /// </summary>
    [Test]
    public async Task KeepsAnswering()
    {
        Skip.When(PublishedExe is null || !OperatingSystem.IsWindows(), "Requires a published exe on Windows (Package workflow).");
        var directory = Directory.CreateTempSubdirectory("scrivener exe ").FullName;
        try
        {
            var exe = Path.Combine(directory, "ScrivenerMcp.exe");
            var previous = Path.Combine(directory, "ScrivenerMcp.previous.exe");
            File.Copy(PublishedExe!, exe);
            await File.WriteAllTextAsync(previous, "another file", TestContext.Current!.Execution.CancellationToken);
            await using (var running = await Connect(checkForUpdates: false, exe))
            {
                var (output, exitCode) = await RunCommand(exe, "rollback");
                await Assert.That(exitCode == 0).IsTrue().Because(output);
                await Assert.That(await File.ReadAllTextAsync(exe, TestContext.Current!.Execution.CancellationToken)).IsEqualTo("another file");

                foreach (var tool in new[] { "project_overview", "wiki_list", "link_status", "verify_integrity" })
                {
                    var result = await running.CallToolAsync(tool, cancellationToken: TestContext.Current!.Execution.CancellationToken);
                    await Assert.That(result.IsError).IsNotEqualTo(true);
                }

                // Return from the kept file when the current exe does not start.
                (output, exitCode) = await RunCommand(previous, "rollback");
                await Assert.That(exitCode == 0).IsTrue().Because(output);
            }

            await Assert.That((await RunCommand(exe, "--version")).ExitCode).IsEqualTo(0);
        }
        finally
        {
            TestParts.Retry.Run(() => Directory.Delete(directory, recursive: true));
        }
    }

    [Test]
    public async Task SeesVersionInstalledUnderItsName()
    {
        Skip.When(PublishedExe is null || !OperatingSystem.IsWindows(), "Requires a published exe on Windows (Package workflow).");
        var directory = Directory.CreateTempSubdirectory("scrivener exe ").FullName;
        try
        {
            var exe = Path.Combine(directory, "ScrivenerMcp.exe");
            File.Copy(PublishedExe!, exe);

            // The same exe with another version of the same length in its resource. It only has to be read, not started.
            var content = await File.ReadAllBytesAsync(exe, TestContext.Current!.Execution.CancellationToken);
            var current = new ExeVersionReader(TestParts.Files).Read(exe)!;
            var key = Encoding.Unicode.GetBytes("ProductVersion\0");
            var changed = content.AsSpan().IndexOf([.. key, .. Encoding.Unicode.GetBytes("\0" + current)]);
            changed = changed >= 0 ? changed + key.Length + 2 : content.AsSpan().IndexOf([.. key, .. Encoding.Unicode.GetBytes(current)]) + key.Length;
            Encoding.Unicode.GetBytes("7.0.1+".PadRight(current.Length, '0')).CopyTo(content, changed);
            var next = Path.Combine(directory, "ScrivenerMcp.previous.exe");
            await File.WriteAllBytesAsync(next, content, TestContext.Current!.Execution.CancellationToken);
            await Assert.That(new ExeVersionReader(TestParts.Files).Read(next)).StartsWith("7.0.1+");

            await using var running = await Connect(checkForUpdates: true, exe);
            await Assert.That(await Status()).DoesNotContain("already installed");

            var (output, exitCode) = await RunCommand(exe, "rollback");
            await Assert.That(exitCode == 0).IsTrue().Because(output);
            await Assert.That(await Status()).Contains("7.0.1 is already installed");

            async Task<string> Status()
            {
                var result = await running.CallToolAsync("server_status", cancellationToken: TestContext.Current!.Execution.CancellationToken);
                return string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text));
            }
        }
        finally
        {
            TestParts.Retry.Run(() => Directory.Delete(directory, recursive: true));
        }
    }
}