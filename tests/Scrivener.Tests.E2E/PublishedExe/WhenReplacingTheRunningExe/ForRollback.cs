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
    [Fact]
    public async Task KeepsAnswering()
    {
        Assert.SkipWhen(PublishedExe is null || !OperatingSystem.IsWindows(), "Requires a published exe on Windows (Package workflow).");
        var directory = Directory.CreateTempSubdirectory("scrivener exe ").FullName;
        try
        {
            var exe = Path.Combine(directory, "ScrivenerMcp.exe");
            var previous = Path.Combine(directory, "ScrivenerMcp.previous.exe");
            File.Copy(PublishedExe!, exe);
            await File.WriteAllTextAsync(previous, "another file", TestContext.Current.CancellationToken);
            await using (var running = await Connect(checkForUpdates: false, exe))
            {
                var (output, exitCode) = await RunCommand(exe, "rollback");
                Assert.True(exitCode == 0, output);
                Assert.Equal("another file", await File.ReadAllTextAsync(exe, TestContext.Current.CancellationToken));

                foreach (var tool in new[] { "project_overview", "wiki_list", "link_status", "verify_integrity" })
                {
                    var result = await running.CallToolAsync(tool, cancellationToken: TestContext.Current.CancellationToken);
                    Assert.NotEqual(true, result.IsError);
                }

                // Return from the kept file when the current exe does not start.
                (output, exitCode) = await RunCommand(previous, "rollback");
                Assert.True(exitCode == 0, output);
            }

            Assert.Equal(0, (await RunCommand(exe, "--version")).ExitCode);
        }
        finally
        {
            TestParts.Retry.Run(() => Directory.Delete(directory, recursive: true));
        }
    }

    [Fact]
    public async Task SeesVersionInstalledUnderItsName()
    {
        Assert.SkipWhen(PublishedExe is null || !OperatingSystem.IsWindows(), "Requires a published exe on Windows (Package workflow).");
        var directory = Directory.CreateTempSubdirectory("scrivener exe ").FullName;
        try
        {
            var exe = Path.Combine(directory, "ScrivenerMcp.exe");
            File.Copy(PublishedExe!, exe);

            // The same exe with another version of the same length in its resource. It only has to be read, not started.
            var content = await File.ReadAllBytesAsync(exe, TestContext.Current.CancellationToken);
            var current = new ExeVersionReader(TestParts.Files).Read(exe)!;
            var key = Encoding.Unicode.GetBytes("ProductVersion\0");
            var changed = content.AsSpan().IndexOf([.. key, .. Encoding.Unicode.GetBytes("\0" + current)]);
            changed = changed >= 0 ? changed + key.Length + 2 : content.AsSpan().IndexOf([.. key, .. Encoding.Unicode.GetBytes(current)]) + key.Length;
            Encoding.Unicode.GetBytes("7.0.1+".PadRight(current.Length, '0')).CopyTo(content, changed);
            var next = Path.Combine(directory, "ScrivenerMcp.previous.exe");
            await File.WriteAllBytesAsync(next, content, TestContext.Current.CancellationToken);
            Assert.StartsWith("7.0.1+", new ExeVersionReader(TestParts.Files).Read(next), StringComparison.Ordinal);

            await using var running = await Connect(checkForUpdates: true, exe);
            Assert.DoesNotContain("already installed", await Status(), StringComparison.Ordinal);

            var (output, exitCode) = await RunCommand(exe, "rollback");
            Assert.True(exitCode == 0, output);
            Assert.Contains("7.0.1 is already installed", await Status(), StringComparison.Ordinal);

            async Task<string> Status()
            {
                var result = await running.CallToolAsync("server_status", cancellationToken: TestContext.Current.CancellationToken);
                return string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text));
            }
        }
        finally
        {
            TestParts.Retry.Run(() => Directory.Delete(directory, recursive: true));
        }
    }
}