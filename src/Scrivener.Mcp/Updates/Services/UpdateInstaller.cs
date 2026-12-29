using System.ComponentModel;
using System.IO.Abstractions;
using System.IO.Compression;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Mcp.Updates.Abstractions;
using Scrivener.Mcp.Updates.Models;


namespace Scrivener.Mcp.Updates.Services;

/// <summary>
/// Replaces the server exe. Windows does not allow overwriting a running exe, but it allows renaming it, so the previous version stays next to it
/// as <c>ScrivenerMcp.previous.exe</c>, and the new one works from the next start. Other files, including appsettings.json, are not touched.
/// </summary>
internal sealed class UpdateInstaller : IUpdateInstaller
{
    private const string PreviousSuffix = ".previous";
    private const string PackageEntry = "ScrivenerMcp.exe";
    private const long MaxExeSize = 500L * 1024 * 1024;

    private readonly string _target;
    private readonly Func<string, ReleaseVersion?> _readVersion;
    private readonly Func<string, CancellationToken, Task<string>> _run;
    private readonly IFileRetry _retry;
    private readonly IFileSystem _fileSystem;

    /// <param name="exePath">The running exe; it may also be the kept previous version.</param>
    /// <param name="readVersion">Version stored in an exe file.</param>
    /// <param name="run">Runs an exe with <c>--version</c> and returns what it printed.</param>
    /// <param name="retry">Waits out short locks on the files it moves.</param>
    /// <param name="fileSystem">The file system the exe lies in.</param>
    internal UpdateInstaller(
        string exePath, Func<string, ReleaseVersion?> readVersion, Func<string, CancellationToken, Task<string>> run, IFileRetry retry, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(exePath);
        ArgumentNullException.ThrowIfNull(readVersion);
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(retry);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _readVersion = readVersion;
        _run = run;
        _retry = retry;
        _fileSystem = fileSystem;
        var name = Path.GetFileNameWithoutExtension(exePath);
        name = name.EndsWith(PreviousSuffix, StringComparison.OrdinalIgnoreCase) ? name[..^PreviousSuffix.Length] : name;
        _target = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(exePath))!, name + Path.GetExtension(exePath));
        PreviousPath = Sibling(PreviousSuffix);
    }

    public ReleaseVersion? Installed => _fileSystem.File.Exists(_target) ? _readVersion(_target) : null;

    public ReleaseVersion? Previous => _fileSystem.File.Exists(PreviousPath) ? _readVersion(PreviousPath) : null;

    public string PreviousPath { get; }

    public async Task InstallAsync(ReleaseVersion version, byte[] package, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(package);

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
                reported = await _run(candidate, cancellationToken).ConfigureAwait(false);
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

    public void Rollback()
    {
        using var _ = Lock();
        if (!_fileSystem.File.Exists(PreviousPath))
        {
            throw new ScrivenerException($"There is no previous version ({PreviousPath}).");
        }

        var restored = Sibling(".new");
        _retry.Run(() => _fileSystem.File.Move(PreviousPath, restored, overwrite: true));
        try
        {
            Swap(restored);
        }
        catch (Exception e)
        {
            var failures = new List<Exception>();
            PutBack(restored, PreviousPath, failures);
            ThrowIfNotPutBack(e, failures);
            throw;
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
        if (_fileSystem.File.Exists(PreviousPath))
        {
            // It may still be running if there was no restart since the last update, and then it cannot be deleted.
            retired = DisposableName();
            _retry.Run(() => _fileSystem.File.Move(PreviousPath, retired));
        }

        var moved = false;
        try
        {
            if (_fileSystem.File.Exists(_target))
            {
                _retry.Run(() => _fileSystem.File.Move(_target, PreviousPath));
                moved = true;
            }

            _retry.Run(() => _fileSystem.File.Move(candidate, _target));
        }
        catch (Exception e)
        {
            var failures = new List<Exception>();
            if (moved)
            {
                PutBack(PreviousPath, _target, failures);
            }

            if (retired is not null)
            {
                PutBack(retired, PreviousPath, failures);
            }

            ThrowIfNotPutBack(e, failures);
            throw;
        }

        RemoveRetired();
    }

    /// <summary>Moves a file back after a failed swap. A failure of the move is noted, so that it stops neither the next move nor the report of the first error.</summary>
    private void PutBack(string from, string to, List<Exception> failures)
    {
        try
        {
            if (_fileSystem.File.Exists(from) && !_fileSystem.File.Exists(to))
            {
                _retry.Run(() => _fileSystem.File.Move(from, to));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            failures.Add(new IOException($"{Path.GetFileName(from)} could not be moved back to {Path.GetFileName(to)}: {e.Message}", e));
        }
    }

    /// <summary>When a file could not be moved back, says which and why, and keeps the error that started it as the first cause.</summary>
    private void ThrowIfNotPutBack(Exception cause, List<Exception> failures)
    {
        if (failures.Count > 0)
        {
            throw new ScrivenerException(
                $"The swap failed ({cause.Message}), and the files in {Path.GetDirectoryName(_target)} are not as they were: {string.Join(" ", failures.Select(f => f.Message))} "
                    + $"If {Path.GetFileName(_target)} is missing, give that name to {Path.GetFileName(PreviousPath)}.",
                new AggregateException([cause, .. failures]));
        }
    }

    private FileStream Lock()
    {
        var path = Path.ChangeExtension(_target, ".update.lock");
        try
        {
            return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
        }
        catch (UnauthorizedAccessException e)
        {
            throw new ScrivenerException($"No permission to write to the server directory: {Path.GetDirectoryName(_target)}.", e);
        }
        catch (IOException e)
        {
            throw new ScrivenerException($"Cannot start the update. Another one is probably in progress. Details: {e.Message}", e);
        }
    }

    private string Sibling(string suffix) =>
        Path.Combine(Path.GetDirectoryName(_target)!, Path.GetFileNameWithoutExtension(_target) + suffix + Path.GetExtension(_target));

    private string DisposableName() => Sibling($".{Guid.NewGuid():N}.old");

    private void RemoveRetired()
    {
        var pattern = $"{Path.GetFileNameWithoutExtension(_target)}.*.old{Path.GetExtension(_target)}";
        foreach (var file in _fileSystem.Directory.EnumerateFiles(Path.GetDirectoryName(_target)!, pattern))
        {
            TryDelete(file);
        }
    }

    private void TryDelete(string path, bool wait = false)
    {
        try
        {
            if (wait)
            {
                _retry.Run(() => _fileSystem.File.Delete(path));
            }
            else
            {
                _fileSystem.File.Delete(path);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The file is still in use. The next update will delete it.
        }
    }
}