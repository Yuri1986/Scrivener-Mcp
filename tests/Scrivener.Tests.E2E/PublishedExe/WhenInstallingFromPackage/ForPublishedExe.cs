using System.IO.Compression;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Models;
using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.E2E.Server;

namespace Scrivener.Tests.E2E.PublishedExe.WhenInstallingFromPackage;

public sealed class ForPublishedExe : ServerTestBase
{
    [Test]
    public async Task ChecksTheVersionAndKeepsThePrevious()
    {
        Skip.When(PublishedExe is null || !OperatingSystem.IsWindows(), "Requires a published exe on Windows (Package workflow).");
        var directory = Directory.CreateTempSubdirectory("scrivener exe ").FullName;
        try
        {
            var exe = Path.Combine(directory, "ScrivenerMcp.exe");
            await File.WriteAllTextAsync(exe, "old version", TestContext.Current!.Execution.CancellationToken);
            using var package = new MemoryStream();
            using (var zip = new ZipArchive(package, ZipArchiveMode.Create, leaveOpen: true))
            {
                zip.CreateEntryFromFile(PublishedExe!, "ScrivenerMcp.exe", CompressionLevel.Fastest);
            }

            var version = ReleaseVersion.Parse((await RunCommand(PublishedExe, "--version")).Output);
            var installer = new UpdateInstallerFactory(new ExeVersionReader(TestParts.Files), new ExeRunner(), TestParts.Retry, TestParts.FileSystem, TestParts.Environment).ForPublishedExe(exe);
            await Assert.ThrowsAsync<ScrivenerException>(() =>
                installer.InstallAsync(version with { Major = 99 }, package.ToArray(), TestContext.Current!.Execution.CancellationToken));
            await Assert.That(await File.ReadAllTextAsync(exe, TestContext.Current!.Execution.CancellationToken)).IsEqualTo("old version");

            await installer.InstallAsync(version, package.ToArray(), TestContext.Current!.Execution.CancellationToken);
            await Assert.That(installer.Installed).IsEqualTo(version);
            await Assert.That(await File.ReadAllTextAsync(installer.PreviousPath, TestContext.Current!.Execution.CancellationToken)).IsEqualTo("old version");
        }
        finally
        {
            TestParts.Retry.Run(() => Directory.Delete(directory, recursive: true));
        }
    }
}