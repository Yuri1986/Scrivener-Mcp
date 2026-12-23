using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Scrivener.Wiki;

internal static partial class YamlText
{
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Tekst w cudzysłowach JSON jest też poprawnym YAML. Zwykłe słowa zostają bez nich.</summary>
    public static string Scalar(string value) =>
        PlainScalar().IsMatch(value) && !ReservedScalar().IsMatch(value) ? value : JsonSerializer.Serialize(value, Json);

    [GeneratedRegex(@"\A\p{L}[\p{L}\p{M}\p{N}_/-]*(?: [\p{L}\p{M}\p{N}_/-]+)*\z")]
    private static partial Regex PlainScalar();

    [GeneratedRegex(@"\A(?:true|false|null|yes|no|on|off|y|n)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReservedScalar();
}
