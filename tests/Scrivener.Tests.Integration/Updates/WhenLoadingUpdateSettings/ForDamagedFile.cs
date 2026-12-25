using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Updates.Services;

namespace Scrivener.Tests.Integration.Updates.WhenLoadingUpdateSettings;

public sealed class ForDamagedFile : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("scrivener-settings-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Test]
    [Arguments("{\n  \"UpdateChannel\": \"rc\"\n  \"GitHubToken\": \"secret-token\"\n}", 3)]
    [Arguments("{\n  \"WikiRoot\": \"C:\\Writing\",\n  \"GitHubToken\": \"secret-token\"\n}", 2)]
    [Arguments("{\n  \"UpdateChannel\": \"rc\",\n  \"GitHubToken\": secret-token\n}", 3)]
    public async Task Names_the_line_with_the_error(string json, int line)
    {
        var (_, output) = Load(json);

        await Assert.That(output).Contains($"near line {line}:");
    }

    [Test]
    [Arguments("{\n  \"GitHubToken\": secret-token\n}")]
    [Arguments("{\n  \"GitHubToken\": \"secret-token\",\n  \"GitHubToken\": \"secret-token\"\n}")]
    public async Task Never_prints_the_token(string json)
    {
        var (_, output) = Load(json);

        await Assert.That(output).Contains("appsettings.json was skipped");
        await Assert.That(output).DoesNotContain("secret");
    }

    [Test]
    public async Task Falls_back_to_the_stable_channel()
    {
        var (options, _) = Load("{ \"UpdateChannel\": \"rc\"");

        await Assert.That(options.UpdateChannel).IsEqualTo("stable");
    }

    [Test]
    public async Task Prints_nothing_for_a_valid_file()
    {
        var (options, output) = Load("{\n  // a comment\n  \"UpdateChannel\": \"rc\",\n}");

        await Assert.That(options.UpdateChannel).IsEqualTo("rc");
        await Assert.That(output).IsEmpty();
    }

    private (ServerOptions Options, string Output) Load(string json)
    {
        File.WriteAllText(Path.Combine(_folder, "appsettings.json"), json);
        using var output = new StringWriter();
        var options = new UpdateSettings(_folder).Load(output);
        return (options, output.ToString());
    }
}