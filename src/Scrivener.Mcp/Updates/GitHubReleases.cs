using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Scrivener.Core;

namespace Scrivener.Mcp.Updates;

/// <summary>A release with its package and checksums. Releases without them are skipped.</summary>
internal sealed record Release(ReleaseVersion Version, string Url, string Notes, ReleaseAsset Package, ReleaseAsset Checksums);

internal sealed record ReleaseAsset(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("size")] long Size);

/// <summary>
/// Releases of this repository on GitHub. The address is fixed and no setting changes it, so the server cannot download an exe from elsewhere.
/// The token is needed only for a private repository. It never reaches logs or messages, and .NET drops it on a redirect.
/// </summary>
internal sealed class GitHubReleases : IDisposable
{
    private const string Repository = "https://api.github.com/repos/Yuri1986/scrivener-mcp";
    private const int PageSize = 100;
    private const int MaxPages = 10;
    private const long MaxPackageSize = 300L * 1024 * 1024;

    private readonly HttpClient http;
    private readonly string? token;

    public GitHubReleases(string? token, HttpMessageHandler? handler = null)
    {
        this.token = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
        http = handler is null ? new HttpClient() : new HttpClient(handler);
        http.Timeout = Timeout.InfiniteTimeSpan;
        http.DefaultRequestHeaders.UserAgent.ParseAdd("ScrivenerMcp");
        http.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
    }

    /// <summary>Complete releases, from the newest version.</summary>
    public async Task<IReadOnlyList<Release>> ListAsync(CancellationToken cancellationToken)
    {
        var releases = new List<Release>();
        for (var page = 1; page <= MaxPages; page++)
        {
            var items = await SendAsync(
                $"{Repository}/releases?per_page={PageSize}&page={page}", "application/vnd.github+json", TimeSpan.FromSeconds(30),
                (content, token) => content.ReadFromJsonAsync<List<ReleaseDto>>(token), cancellationToken).ConfigureAwait(false) ?? [];
            releases.AddRange(items.Select(ToRelease).OfType<Release>());
            if (items.Count < PageSize)
            {
                break;
            }
        }

        return [.. releases.OrderByDescending(r => r.Version)];
    }

    /// <summary>Downloads the zip and compares it with SHA256SUMS.txt. This detects a damaged download, but not a substituted release.</summary>
    public async Task<byte[]> DownloadAsync(Release release, CancellationToken cancellationToken)
    {
        if (release.Package.Size is <= 0 or > MaxPackageSize || release.Checksums.Size is <= 0 or > 64 * 1024)
        {
            throw new ScrivenerException($"The release {release.Version} has files of an unexpected size.");
        }

        var sums = Encoding.UTF8.GetString(await DownloadAsync(release.Checksums, cancellationToken).ConfigureAwait(false));
        var expected = sums.Split('\n', StringSplitOptions.TrimEntries)
            .Select(line => line.Split([' ', '*'], 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .FirstOrDefault(parts => parts.Length == 2 && parts[1].TrimStart('*') == release.Package.Name)?[0]
            ?? throw new ScrivenerException($"SHA256SUMS.txt of the release {release.Version} has no checksum for {release.Package.Name}.");

        var package = await DownloadAsync(release.Package, cancellationToken).ConfigureAwait(false);
        return string.Equals(Convert.ToHexString(SHA256.HashData(package)), expected, StringComparison.OrdinalIgnoreCase)
            ? package
            : throw new ScrivenerException($"The checksum of {release.Package.Name} does not match. The downloaded file is damaged; nothing was changed.");
    }

    public void Dispose() => http.Dispose();

    private static Release? ToRelease(ReleaseDto dto)
    {
        if (dto.Draft || ReleaseVersion.TryParse(dto.Tag) is not { } version || dto.Tag != $"v{version}" || dto.Prerelease != (version.Kind != ReleaseKind.Stable))
        {
            return null;
        }

        var package = dto.Assets.FirstOrDefault(a => a.Name == $"ScrivenerMcp-{version}-win-x64.zip");
        var checksums = dto.Assets.FirstOrDefault(a => a.Name == "SHA256SUMS.txt");
        return package is null || checksums is null ? null : new(version, dto.Url, dto.Body ?? "", package, checksums);
    }

    private Task<byte[]> DownloadAsync(ReleaseAsset asset, CancellationToken cancellationToken) => SendAsync(
        string.Create(CultureInfo.InvariantCulture, $"{Repository}/releases/assets/{asset.Id}"), "application/octet-stream", TimeSpan.FromMinutes(10),
        async (content, token) =>
        {
            using var buffer = new MemoryStream(capacity: (int)asset.Size);
            using var stream = await content.ReadAsStreamAsync(token).ConfigureAwait(false);
            var chunk = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(chunk, token).ConfigureAwait(false)) > 0)
            {
                if (buffer.Length + read > asset.Size)
                {
                    break;
                }

                buffer.Write(chunk, 0, read);
            }

            return read == 0 && buffer.Length == asset.Size
                ? buffer.ToArray()
                : throw new ScrivenerException($"The downloaded file {asset.Name} has a different size than in the release.");
        }, cancellationToken);

    private async Task<T> SendAsync<T>(
        string url, string accept, TimeSpan timeout, Func<HttpContent, CancellationToken, Task<T>> read, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.ParseAdd(accept);
        request.Headers.Authorization = Authorization();
        try
        {
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
            return response.IsSuccessStatusCode
                ? await read(response.Content, limit.Token).ConfigureAwait(false)
                : throw new ScrivenerException(Explain(response.StatusCode));
        }
        catch (OperationCanceledException e) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ScrivenerException("GitHub did not respond in time.", e);
        }
        catch (Exception e) when (e is HttpRequestException or IOException or JsonException)
        {
            throw new ScrivenerException($"Could not download data from GitHub: {e.Message}", e);
        }
    }

    /// <summary>An invalid token is reported only by a request, so that it does not stop the server from starting. The .NET exception would quote its value.</summary>
    private AuthenticationHeaderValue? Authorization() => token is null ? null
        : token.All(c => c is > ' ' and <= '~') ? new AuthenticationHeaderValue("Bearer", token)
        : throw new ScrivenerException("GitHubToken contains forbidden characters.");

    private string Explain(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized => "GitHub rejected GitHubToken. The token has expired or is invalid.",
        HttpStatusCode.NotFound when token is null =>
            "GitHub does not show the releases (404). The repository is private, so GitHubToken is needed until it becomes public.",
        HttpStatusCode.NotFound => "GitHub does not show the releases (404). Check that GitHubToken has access to the repository (Contents: Read-only).",
        HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests => "GitHub refused (rate limit or missing permissions). Try again in an hour.",
        _ => $"GitHub responded with the error {(int)status}.",
    };

    private sealed record ReleaseDto(
        [property: JsonPropertyName("tag_name")] string? Tag,
        [property: JsonPropertyName("html_url")] string Url,
        [property: JsonPropertyName("body")] string? Body,
        [property: JsonPropertyName("draft")] bool Draft,
        [property: JsonPropertyName("prerelease")] bool Prerelease,
        [property: JsonPropertyName("assets")] IReadOnlyList<ReleaseAsset> Assets);
}
