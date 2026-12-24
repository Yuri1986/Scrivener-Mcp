using System.ComponentModel;
using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using Scrivener.Core;
using Scrivener.Core.IO;

namespace Scrivener.Mcp.Updates;

/// <summary>
/// Replaces the server exe. Windows does not allow overwriting a running exe, but it allows renaming it, so the previous version stays next to it
/// as <c>ScrivenerMcp.previous.exe</c>, and the new one works from the next start. Other files, including appsettings.json, are not touched.
/// </summary>
internal sealed class UpdateInstaller
{
    private const string PreviousSuffix = ".previous";
    private const string PackageEntry = "ScrivenerMcp.exe";
    private const long MaxExeSize = 500L * 1024 * 1024;

    private readonly string target;
    private readonly string previous;
    private readonly Func<string, ReleaseVersion?> readVersion;
    private readonly Func<string, CancellationToken, Task<string>> run;

    /// <param name="exePath">The running exe; it may also be the kept previous version.</param>
    /// <param name="readVersion">Version stored in an exe file.</param>
    /// <param name="run">Runs an exe with <c>--version</c> and returns what it printed.</param>
    internal UpdateInstaller(string exePath, Func<string, ReleaseVersion?> readVersion, Func<string, CancellationToken, Task<string>> run)
    {
        var name = Path.GetFileNameWithoutExtension(exePath);
        name = name.EndsWith(PreviousSuffix, StringComparison.OrdinalIgnoreCase) ? name[..^PreviousSuffix.Length] : name;
        target = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(exePath))!, name + Path.GetExtension(exePath));
        previous = Sibling(PreviousSuffix);
        this.readVersion = readVersion;
        this.run = run;
    }

    public static UpdateInstaller ForCurrentProcess()
    {
        // There is no ScrivenerMcp.dll next to a released exe. There is one in a development build, whose exe does not work without it.
        return OperatingSystem.IsWindows() && Environment.ProcessPath is { } path && !File.Exists(Path.Combine(AppContext.BaseDirectory, "ScrivenerMcp.dll"))
            ? ForPublishedExe(path)
            : throw new ScrivenerException("Updating works only for a released ScrivenerMcp.exe, on Windows.");
    }

    internal static UpdateInstaller ForPublishedExe(string path) => new(path, ReadFileVersion, RunVersionAsync);

    /// <summary>The version that will run next time.</summary>
    public ReleaseVersion? Installed => File.Exists(target) ? readVersion(target) : null;

    public ReleaseVersion? Previous => File.Exists(previous) ? readVersion(previous) : null;

    public string PreviousPath => previous;

    /// <summary>
    /// Installs the exe from the package. Runs it on trial before the swap, so a file that is damaged or blocked by Windows changes nothing.
    /// </summary>
    public async Task InstallAsync(ReleaseVersion version, byte[] package, CancellationToken cancellationToken)
    {
        using var _ = Lock();
        if (version == Installed)
        {
            // Another server instance was faster. A repeated swap would erase the previous version.
            return;
        }

        // Windows holds the exe for a moment after the trial run. A unique name keeps the remains of a failed attempt from blocking the next one,
        // and the ".old" ending lets the next successful update delete them.
        var candidate = DisposableName();
        try
        {
            Extract(package, candidate);
            string reported;
            try
            {
                reported = await run(candidate, cancellationToken).ConfigureAwait(false);
            }
            catch (Win32Exception e)
            {
                throw new ScrivenerException(
                    $"Windows did not allow version {version} to run, so the old one stays. The exe is not signed and may have been blocked by " +
                    $"Smart App Control. Details: {e.Message}", e);
            }

            if (ReleaseVersion.TryParse(reported) != version)
            {
                throw new ScrivenerException($"The downloaded exe does not run correctly as version {version}, so the old one stays.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            Swap(candidate);
        }
        finally
        {
            TryDelete(candidate, wait: true);
        }
    }

    /// <summary>Swaps the current and the previous version, so repeating it returns to the newer one.</summary>
    public void Rollback()
    {
        using var _ = Lock();
        if (!File.Exists(previous))
        {
            throw new ScrivenerException($"There is no previous version ({previous}).");
        }

        var restored = Sibling(".new");
        AtomicFileWriter.Retry(() => File.Move(previous, restored, overwrite: true));
        try
        {
            Swap(restored);
        }
        catch
        {
            if (!File.Exists(previous) && File.Exists(restored))
            {
                File.Move(restored, previous);
            }

            throw;
        }
    }

    /// <summary>
    /// Loads all libraries of the server. The exe contains them, and .NET loads them on first use by opening the file by name.
    /// After the swap another file has that name, and the running server used to crash, possibly in the middle of a write.
    /// </summary>
    public static void PreloadAssemblies()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<Assembly>([typeof(UpdateInstaller).Assembly]);
        while (queue.TryDequeue(out var assembly))
        {
            foreach (var name in assembly.GetReferencedAssemblies().Where(n => seen.Add(n.Name!)))
            {
                try
                {
                    queue.Enqueue(Assembly.Load(name));
                }
                catch (Exception e) when (e is IOException or BadImageFormatException)
                {
                    // A library that is missing now will be missing later too.
                }
            }
        }
    }

    private static ReleaseVersion? ReadFileVersion(string path) => ReleaseVersion.TryParse(FileVersionInfo.GetVersionInfo(path).ProductVersion);

    private static async Task<string> RunVersionAsync(string path, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(60));
        using var process = Process.Start(new ProcessStartInfo(path, UpdateCommand.VersionArgument)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
        })!;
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

    private static void Extract(byte[] package, string destination)
    {
        try
        {
            using var zip = new ZipArchive(new MemoryStream(package, writable: false), ZipArchiveMode.Read);
            var entry = zip.GetEntry(PackageEntry);
            if (entry is null || entry.Length is 0 or > MaxExeSize)
            {
                throw new ScrivenerException($"The package does not contain a valid {PackageEntry}.");
            }

            using var source = entry.Open();
            using var file = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None);
            source.CopyTo(file);
            file.Flush(flushToDisk: true);
        }
        catch (InvalidDataException e)
        {
            throw new ScrivenerException("The downloaded package is damaged.", e);
        }
    }

    /// <summary>The current exe becomes the previous one, and <paramref name="candidate"/> the current one. An error restores the state from before the change.</summary>
    private void Swap(string candidate)
    {
        string? retired = null;
        if (File.Exists(previous))
        {
            // It may still be running if there was no restart since the last update, and then it cannot be deleted.
            retired = DisposableName();
            AtomicFileWriter.Retry(() => File.Move(previous, retired));
        }

        var moved = false;
        try
        {
            if (File.Exists(target))
            {
                AtomicFileWriter.Retry(() => File.Move(target, previous));
                moved = true;
            }

            AtomicFileWriter.Retry(() => File.Move(candidate, target));
        }
        catch
        {
            if (moved)
            {
                AtomicFileWriter.Retry(() => File.Move(previous, target));
            }

            if (retired is not null)
            {
                AtomicFileWriter.Retry(() => File.Move(retired, previous));
            }

            throw;
        }

        RemoveRetired();
    }

    private FileStream Lock()
    {
        var path = Path.ChangeExtension(target, ".update.lock");
        try
        {
            return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
        }
        catch (UnauthorizedAccessException e)
        {
            throw new ScrivenerException($"No permission to write to the server directory: {Path.GetDirectoryName(target)}.", e);
        }
        catch (IOException e)
        {
            throw new ScrivenerException($"Cannot start the update. Another one is probably in progress. Details: {e.Message}", e);
        }
    }

    private string Sibling(string suffix) =>
        Path.Combine(Path.GetDirectoryName(target)!, Path.GetFileNameWithoutExtension(target) + suffix + Path.GetExtension(target));

    private string DisposableName() => Sibling($".{Guid.NewGuid():N}.old");

    private void RemoveRetired()
    {
        var pattern = $"{Path.GetFileNameWithoutExtension(target)}.*.old{Path.GetExtension(target)}";
        foreach (var file in Directory.EnumerateFiles(Path.GetDirectoryName(target)!, pattern))
        {
            TryDelete(file);
        }
    }

    private static void TryDelete(string path, bool wait = false)
    {
        try
        {
            if (wait)
            {
                AtomicFileWriter.Retry(() => File.Delete(path));
            }
            else
            {
                File.Delete(path);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The file is still in use. The next update will delete it.
        }
    }
}
