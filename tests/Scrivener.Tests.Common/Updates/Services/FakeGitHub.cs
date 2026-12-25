using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Scrivener.Tests.Common.Updates.Services;

/// <summary>Imitates the GitHub API. The "exe" in the package is a text file with the version number.</summary>
public sealed class FakeGitHub : HttpMessageHandler
{
    private readonly List<object> _releases = [];
    private readonly Dictionary<string, byte[]> _assets = [];

    public List<(string Url, string? Authorization)> Requests { get; } = [];

    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

    public FakeGitHub Add(string version, bool draft = false, bool? prerelease = null, bool complete = true, bool corrupted = false, string? exe = null, string body = "")
    {
        var name = $"ScrivenerMcp-{version}-win-x64.zip";
        var zip = Zip(exe ?? version);
        var sums = Encoding.UTF8.GetBytes($"{Convert.ToHexStringLower(SHA256.HashData(zip))}  {name}\n");
        if (corrupted)
        {
            zip[^1] ^= 1;
        }

        object[] files = complete ? [Asset(name, zip), Asset("SHA256SUMS.txt", sums)] : [Asset(name, zip)];
        _releases.Add(new
        {
            tag_name = "v" + version,
            html_url = "https://example.invalid/v" + version,
            body,
            draft,
            prerelease = prerelease ?? version.Contains('-', StringComparison.Ordinal),
            assets = files,
        });
        return this;
    }

    public static byte[] Zip(string exe, string entry = "ScrivenerMcp.exe")
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(zip.CreateEntry(entry).Open());
            writer.Write(exe);
        }

        return buffer.ToArray();
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.AbsoluteUri;
        Requests.Add((url, request.Headers.Authorization?.ToString()));
        return Task.FromResult(new HttpResponseMessage(Status)
        {
            Content = new ByteArrayContent(url.Contains("/assets/", StringComparison.Ordinal) ? _assets[url.Split('/')[^1]] : JsonSerializer.SerializeToUtf8Bytes(_releases)),
        });
    }

    private object Asset(string name, byte[] content)
    {
        var id = _assets.Count + 1;
        _assets[id.ToString(CultureInfo.InvariantCulture)] = content;
        return new { id, name, size = content.Length };
    }
}