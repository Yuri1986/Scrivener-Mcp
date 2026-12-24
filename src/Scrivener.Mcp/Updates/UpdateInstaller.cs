using System.ComponentModel;
using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using Scrivener.Core;
using Scrivener.Core.IO;

namespace Scrivener.Mcp.Updates;

/// <summary>
/// Podmienia exe serwera. Windows nie pozwala nadpisać działającego exe, ale pozwala zmienić mu nazwę, więc poprzednia wersja zostaje obok
/// jako <c>ScrivenerMcp.previous.exe</c>, a nowa działa od następnego uruchomienia. Innych plików, w tym appsettings.json, nie dotyka.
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

    /// <param name="exePath">Działający exe; może to być też zachowana poprzednia wersja.</param>
    /// <param name="readVersion">Wersja zapisana w pliku exe.</param>
    /// <param name="run">Uruchamia exe z <c>--version</c> i zwraca to, co wypisał.</param>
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
        // Obok exe z wydania nie ma ScrivenerMcp.dll. Jest przy buildzie deweloperskim, którego exe bez niej nie działa.
        return OperatingSystem.IsWindows() && Environment.ProcessPath is { } path && !File.Exists(Path.Combine(AppContext.BaseDirectory, "ScrivenerMcp.dll"))
            ? ForPublishedExe(path)
            : throw new ScrivenerException("Aktualizacja działa tylko dla ScrivenerMcp.exe z wydania, na Windows.");
    }

    internal static UpdateInstaller ForPublishedExe(string path) => new(path, ReadFileVersion, RunVersionAsync);

    /// <summary>Wersja, która uruchomi się następnym razem.</summary>
    public ReleaseVersion? Installed => File.Exists(target) ? readVersion(target) : null;

    public ReleaseVersion? Previous => File.Exists(previous) ? readVersion(previous) : null;

    public string PreviousPath => previous;

    /// <summary>
    /// Instaluje exe z paczki. Przed podmianą uruchamia go na próbę, więc plik uszkodzony albo zablokowany przez Windows niczego nie zmienia.
    /// </summary>
    public async Task InstallAsync(ReleaseVersion version, byte[] package, CancellationToken cancellationToken)
    {
        using var _ = Lock();
        if (version == Installed)
        {
            // Druga instancja serwera zdążyła wcześniej. Powtórna podmiana skasowałaby poprzednią wersję.
            return;
        }

        // Windows trzyma exe jeszcze chwilę po próbnym uruchomieniu. Własna nazwa sprawia, że resztka po nieudanej próbie nie blokuje następnej,
        // a końcówka „.old”, że usunie ją najbliższa udana aktualizacja.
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
                    $"Windows nie pozwolił uruchomić wersji {version}, więc została stara. Exe nie jest podpisany i mogła go zablokować " +
                    $"Inteligentna kontrola aplikacji (Smart App Control). Szczegóły: {e.Message}", e);
            }

            if (ReleaseVersion.TryParse(reported) != version)
            {
                throw new ScrivenerException($"Pobrany exe nie uruchamia się poprawnie jako wersja {version}, więc została stara.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            Swap(candidate);
        }
        finally
        {
            TryDelete(candidate, wait: true);
        }
    }

    /// <summary>Zamienia miejscami bieżącą i poprzednią wersję, więc powtórzenie wraca do nowszej.</summary>
    public void Rollback()
    {
        using var _ = Lock();
        if (!File.Exists(previous))
        {
            throw new ScrivenerException($"Nie ma poprzedniej wersji ({previous}).");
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
    /// Wczytuje wszystkie biblioteki serwera. Exe zawiera je w sobie, a .NET doczytuje je przy pierwszym użyciu, otwierając plik po nazwie.
    /// Po podmianie pod tą nazwą jest inny plik i działający serwer kończył się awarią, być może w środku zapisu.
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
                    // Biblioteki, której nie ma teraz, nie będzie też później.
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
            // Zamknięte wejście kończy też wersję, która nie zna tego argumentu i uruchomiła się jako serwer.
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
                throw new ScrivenerException($"Paczka nie zawiera poprawnego {PackageEntry}.");
            }

            using var source = entry.Open();
            using var file = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None);
            source.CopyTo(file);
            file.Flush(flushToDisk: true);
        }
        catch (InvalidDataException e)
        {
            throw new ScrivenerException("Pobrana paczka jest uszkodzona.", e);
        }
    }

    /// <summary>Bieżący exe staje się poprzednim, a <paramref name="candidate"/> bieżącym. Przy błędzie wraca stan sprzed zmiany.</summary>
    private void Swap(string candidate)
    {
        string? retired = null;
        if (File.Exists(previous))
        {
            // Może jeszcze działać, gdy od ostatniej aktualizacji nie było restartu, a wtedy nie da się go usunąć.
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
            throw new ScrivenerException($"Brak prawa zapisu w katalogu serwera: {Path.GetDirectoryName(target)}.", e);
        }
        catch (IOException e)
        {
            throw new ScrivenerException($"Nie można rozpocząć aktualizacji. Prawdopodobnie trwa już inna. Szczegóły: {e.Message}", e);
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
            // Plik jest jeszcze używany. Usunie go następna aktualizacja.
        }
    }
}
