using System.Text;
using Microsoft.Extensions.Configuration;
using Scrivener.Core;
using Scrivener.Core.Configuration;

namespace Scrivener.Mcp.Updates;

/// <summary>
/// Aktualizacja z terminala, bez Claude i bez protokołu MCP. Działa niezależnie od CheckForUpdates i przy uszkodzonym appsettings.json,
/// żeby dało się nią naprawić serwer, który nie wstaje. Tylko tutaj stdout służy do zwykłych komunikatów.
/// </summary>
internal static class UpdateCommand
{
    public const string VersionArgument = "--version";
    public const string RollbackArgument = "rollback";
    private const string UpdateArgument = "update";

    private const string Usage = """
        Użycie:
          ScrivenerMcp.exe update                    najnowsza wersja z kanału UpdateChannel w appsettings.json (domyślnie stable)
          ScrivenerMcp.exe update --channel rc|dev   jednorazowo inny kanał
          ScrivenerMcp.exe update 1.2.0-rc.1         podana wersja, także starsza
          ScrivenerMcp.exe update --check            tylko sprawdza, niczego nie instaluje
          ScrivenerMcp.exe rollback                  wraca do poprzedniej wersji
          ScrivenerMcp.exe --version                 wypisuje wersję
        """;

    public static bool Recognizes(string[] args) => args is [VersionArgument or RollbackArgument or UpdateArgument, ..];

    public static async Task<int> RunAsync(string[] args)
    {
        var encoding = Console.OutputEncoding;
        Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        try
        {
            using var stop = new CancellationTokenSource();
            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true;
                stop.Cancel();
            };
            return await RunAsync(args, LoadOptions, CreateUpdater, Console.Out, stop.Token).ConfigureAwait(false);
        }
        finally
        {
            Console.OutputEncoding = encoding;
        }
    }

    internal static async Task<int> RunAsync(
        string[] args, Func<TextWriter, ServerOptions> loadOptions, Func<string?, Updater> createUpdater, TextWriter output, CancellationToken cancellationToken)
    {
        try
        {
            switch (args)
            {
                case [VersionArgument]:
                    await output.WriteLineAsync(ReleaseVersion.RunningText).ConfigureAwait(false);
                    return 0;
                case [RollbackArgument]:
                    // Bez ustawień i sieci: powrót nie może zależeć od niczego, co mogło się zepsuć.
                    await output.WriteLineAsync(createUpdater(null).Rollback()).ConfigureAwait(false);
                    return 0;
                case [UpdateArgument, .. var rest] when ParseUpdate(rest) is { } request:
                    var options = loadOptions(output);
                    await UpdateAsync(request, options, createUpdater(options.GitHubToken), output, cancellationToken).ConfigureAwait(false);
                    return 0;
                default:
                    await output.WriteLineAsync(Usage).ConfigureAwait(false);
                    return 2;
            }
        }
        catch (Exception e) when (e is ScrivenerException or IOException or UnauthorizedAccessException)
        {
            await output.WriteLineAsync($"Błąd: {e.Message}").ConfigureAwait(false);
            return 1;
        }
        catch (OperationCanceledException)
        {
            await output.WriteLineAsync("Przerwano. Niczego nie zmieniono.").ConfigureAwait(false);
            return 1;
        }
    }

    private static async Task UpdateAsync(Request request, ServerOptions options, Updater updater, TextWriter output, CancellationToken cancellationToken)
    {
        await output.WriteLineAsync($"Uruchomiona wersja: {ReleaseVersion.RunningText}").ConfigureAwait(false);
        Release? release;
        if (request.Version is { } version)
        {
            release = await updater.FindAsync(version, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            release = await updater.FindLatestAsync(ReleaseVersion.ParseChannel(request.Channel ?? options.UpdateChannel), cancellationToken).ConfigureAwait(false);
            if (release is null)
            {
                await output.WriteLineAsync("W tym kanale nie ma jeszcze żadnego wydania. Inne kanały: --channel rc albo --channel dev.").ConfigureAwait(false);
                return;
            }

            if (!release.Version.IsNewerThan(updater.Running))
            {
                await output.WriteLineAsync($"Nie ma nowszej wersji. Najnowsza w tym kanale: {release.Version}.").ConfigureAwait(false);
                return;
            }
        }

        await output.WriteLineAsync($"Wydanie: {release.Version}, {release.Url}").ConfigureAwait(false);
        if (!request.CheckOnly)
        {
            await output.WriteLineAsync("Pobieranie i sprawdzanie…").ConfigureAwait(false);
            await output.WriteLineAsync(await updater.InstallAsync(release, cancellationToken).ConfigureAwait(false)).ConfigureAwait(false);
        }
    }

    private static Request? ParseUpdate(string[] args)
    {
        var request = new Request(null, null, false);
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--check":
                    request = request with { CheckOnly = true };
                    break;
                case "--channel" when i + 1 < args.Length:
                    request = request with { Channel = args[++i] };
                    break;
                case var text when request.Version is null && !text.StartsWith('-'):
                    request = request with { Version = ReleaseVersion.Parse(text) };
                    break;
                default:
                    return null;
            }
        }

        return request.Version is not null && request.Channel is not null ? null : request;
    }

    private static Updater CreateUpdater(string? token)
    {
        UpdateInstaller.PreloadAssemblies();
        return new Updater(new GitHubReleases(token), UpdateInstaller.ForCurrentProcess, ReleaseVersion.Running);
    }

    /// <summary>Uszkodzony plik ustawień nie może zablokować naprawy, więc zostają wtedy zmienne środowiskowe i wartości domyślne.</summary>
    private static ServerOptions LoadOptions(TextWriter output)
    {
        try
        {
            return Bind(new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory).AddJsonFile("appsettings.json", optional: true));
        }
        catch (Exception e) when (e is InvalidDataException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            output.WriteLine("Uwaga: pominięto appsettings.json, bo nie da się go wczytać.");
            return Bind(new ConfigurationBuilder());
        }

        // Tylko te dwa ustawienia: błędna wartość innego nie ma tu znaczenia.
        static ServerOptions Bind(IConfigurationBuilder builder)
        {
            var configuration = builder.AddEnvironmentVariables(prefix: "SCRIVENERMCP_").Build();
            return new ServerOptions
            {
                UpdateChannel = configuration[nameof(ServerOptions.UpdateChannel)] ?? "stable",
                GitHubToken = configuration[nameof(ServerOptions.GitHubToken)],
            };
        }
    }

    private sealed record Request(ReleaseVersion? Version, string? Channel, bool CheckOnly);
}
