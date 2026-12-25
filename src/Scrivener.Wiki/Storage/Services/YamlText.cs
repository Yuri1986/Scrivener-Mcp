using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

using Scrivener.Wiki.Storage.Abstractions;

namespace Scrivener.Wiki.Storage.Services;

public sealed partial class YamlText : IYamlText
{
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public string Scalar(string value) =>
        PlainScalar().IsMatch(value) && !ReservedScalar().IsMatch(value) ? value : JsonSerializer.Serialize(value, Json);

    [GeneratedRegex(@"\A\p{L}[\p{L}\p{M}\p{N}_/-]*(?: [\p{L}\p{M}\p{N}_/-]+)*\z")]
    private static partial Regex PlainScalar();

    [GeneratedRegex(@"\A(?:true|false|null|yes|no|on|off|y|n)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReservedScalar();
}