using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Abstractions;
using Scrivener.Mcp.Updates.Models;


namespace Scrivener.Mcp.Updates.Services;

/// <summary>
/// Update from a terminal, without Claude and the MCP protocol. Works regardless of CheckForUpdates and with a damaged appsettings.json,
/// so that it can repair a server that does not start. Only here does stdout carry ordinary messages.
/// </summary>
internal sealed class UpdateCommand
{
    public const string VersionArgument = "--version";
    public const string RollbackArgument = "rollback";
    private const string UpdateArgument = "update";

    private const string Usage = """
        Usage:
          ScrivenerMcp.exe update                    newest version from the UpdateChannel in appsettings.json (stable by default)
          ScrivenerMcp.exe update --channel rc|dev   another channel, this time only
          ScrivenerMcp.exe update 1.2.0-rc.1         the given version, also an older one
          ScrivenerMcp.exe update --check            only checks, installs nothing
          ScrivenerMcp.exe rollback                  returns to the previous version
          ScrivenerMcp.exe --version                 prints the version
        """;

    private readonly string[] _args;
    private readonly IUpdateSettings _settings;
    private readonly IUpdaterFactory _updaters;
    private readonly IAssemblyPreloader _preloader;

    /// <param name="args">The arguments the exe was started with.</param>
    /// <param name="settings">Loads the settings an update needs.</param>
    /// <param name="updaters">Creates the updater once the settings are known.</param>
    /// <param name="preloader">Runs before an updater is created, because the exe may be replaced while this process still runs.</param>
    public UpdateCommand(string[] args, IUpdateSettings settings, IUpdaterFactory updaters, IAssemblyPreloader preloader)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(updaters);
        ArgumentNullException.ThrowIfNull(preloader);

        _args = args;
        _settings = settings;
        _updaters = updaters;
        _preloader = preloader;
    }

    /// <summary>Whether the arguments ask for a terminal command rather than for the server.</summary>
    public bool IsRequested => _args is [VersionArgument or RollbackArgument or UpdateArgument, ..];

    /// <summary>Runs the command in the console, printing in UTF-8 and stopping on Ctrl+C.</summary>
    public async Task<int> RunInConsoleAsync()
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
            return await RunAsync(Console.Out, stop.Token).ConfigureAwait(false);
        }
        finally
        {
            Console.OutputEncoding = encoding;
        }
    }

    internal async Task<int> RunAsync(TextWriter output, CancellationToken cancellationToken)
    {
        try
        {
            switch (_args)
            {
                case [VersionArgument]:
                    await output.WriteLineAsync(ReleaseVersion.RunningText).ConfigureAwait(false);
                    return 0;
                case [RollbackArgument]:
                    // Without settings and network: a rollback must not depend on anything that may be broken.
                    await output.WriteLineAsync(CreateUpdater(null).Rollback()).ConfigureAwait(false);
                    return 0;
                case [UpdateArgument, .. var rest] when ParseUpdate(rest) is { } request:
                    var options = _settings.Load(output);
                    await UpdateAsync(request, options, CreateUpdater(options.GitHubToken), output, cancellationToken).ConfigureAwait(false);
                    return 0;
                default:
                    await output.WriteLineAsync(Usage).ConfigureAwait(false);
                    return 2;
            }
        }
        catch (Exception e) when (e is ScrivenerException or IOException or UnauthorizedAccessException)
        {
            await output.WriteLineAsync($"Error: {e.Message}").ConfigureAwait(false);
            return 1;
        }
        catch (OperationCanceledException)
        {
            await output.WriteLineAsync("Interrupted. Nothing was changed.").ConfigureAwait(false);
            return 1;
        }
    }

    private static async Task UpdateAsync(Request request, ServerOptions options, Updater updater, TextWriter output, CancellationToken cancellationToken)
    {
        await output.WriteLineAsync($"Running version: {ReleaseVersion.RunningText}").ConfigureAwait(false);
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
                await output.WriteLineAsync("This channel has no releases yet. Other channels: --channel rc or --channel dev.").ConfigureAwait(false);
                return;
            }

            if (!release.Version.IsNewerThan(updater.Running))
            {
                await output.WriteLineAsync($"There is no newer version. The newest in this channel: {release.Version}.").ConfigureAwait(false);
                return;
            }
        }

        await output.WriteLineAsync($"Release: {release.Version}, {release.Url}").ConfigureAwait(false);
        if (!request.CheckOnly)
        {
            await output.WriteLineAsync("Downloading and verifying…").ConfigureAwait(false);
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

    private Updater CreateUpdater(string? token)
    {
        _preloader.Preload();
        return _updaters.Create(token);
    }

    private sealed record Request(ReleaseVersion? Version, string? Channel, bool CheckOnly);
}