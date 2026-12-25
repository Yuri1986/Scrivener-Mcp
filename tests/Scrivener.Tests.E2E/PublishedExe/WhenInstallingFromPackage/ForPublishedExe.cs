using System.IO.Compression;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Mcp.Updates.Models;
using Scrivener.Mcp.Updates.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.E2E.Server;

namespace Scrivener.Tests.E2E.PublishedExe.WhenInstallingFromPackage;

public sealed class ForPublishedExe : ServerTestBase
{
    [Fact]
    public async Task ChecksTheVersionAndKeepsThePrevious()
    {
        Assert.SkipWhen(PublishedExe is null || !OperatingSystem.IsWindows(), "Requires a published exe on Windows (Package workflow).");
        var directory = Directory.CreateTempSubdirectory("scrivener exe ").FullName;
        try
        {
            var exe = Path.Combine(directory, "ScrivenerMcp.exe");
            await File.WriteAllTextAsync(exe, "old version", TestContext.Current.CancellationToken);
            using var package = new MemoryStream();
            using (var zip = new ZipArchive(package, ZipArchiveMode.Create, leaveOpen: true))
            {
                zip.CreateEntryFromFile(PublishedExe!, "ScrivenerMcp.exe", CompressionLevel.Fastest);
            }

            var version = ReleaseVersion.Parse((await RunCommand(PublishedExe, "--version")).Output);
            var installer = new UpdateInstallerFactory(new ExeVersionReader(TestParts.Files), new ExeRunner(), TestParts.Retry).ForPublishedExe(exe);
            await Assert.ThrowsAsync<ScrivenerException>(() =>
                installer.InstallAsync(version with { Major = 99 }, package.ToArray(), TestContext.Current.CancellationToken));
            Assert.Equal("old version", await File.ReadAllTextAsync(exe, TestContext.Current.CancellationToken));

            await installer.InstallAsync(version, package.ToArray(), TestContext.Current.CancellationToken);
            Assert.Equal(version, installer.Installed);
            Assert.Equal("old version", await File.ReadAllTextAsync(installer.PreviousPath, TestContext.Current.CancellationToken));
        }
        finally
        {
            TestParts.Retry.Run(() => Directory.Delete(directory, recursive: true));
        }
    }
}