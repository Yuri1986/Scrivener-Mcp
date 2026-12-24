using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Scrivener.Core;

namespace Scrivener.Mcp.Updates;

/// <summary>Rodzaj wydania. Kolejność ma znaczenie: przy tym samym X.Y.Z wyższy rodzaj jest nowszą wersją.</summary>
internal enum ReleaseKind
{
    Local,
    Dev,
    Rc,
    Stable,
}

/// <summary>Numer wersji z docs/RELEASING.md: X.Y.Z, X.Y.Z-rc.N albo X.Y.Z-dev.N.</summary>
internal sealed partial record ReleaseVersion(int Major, int Minor, int Patch, ReleaseKind Kind, int Number) : IComparable<ReleaseVersion>
{
    /// <summary>Wersja działającego serwera. Build lokalny albo próbny (0.0.0-local) jest starszy od każdego wydania.</summary>
    public static ReleaseVersion Running { get; } = TryParse(RunningText) ?? new(0, 0, 0, ReleaseKind.Local, 0);

    /// <summary>Wersja działającego serwera bez identyfikatora commita.</summary>
    public static string RunningText =>
        (typeof(ReleaseVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?").Split('+')[0];

    /// <summary>Przyjmuje też tag (v1.2.3) i wersję z identyfikatorem commita po „+”. Inny zapis daje <c>null</c>.</summary>
    public static ReleaseVersion? TryParse(string? text)
    {
        var match = Pattern().Match(text?.Trim() ?? "");
        return match.Success && Number("major", out var major) && Number("minor", out var minor) && Number("patch", out var patch) && Number("n", out var n)
            ? new(major, minor, patch, match.Groups["kind"].Value switch { "rc" => ReleaseKind.Rc, "dev" => ReleaseKind.Dev, _ => ReleaseKind.Stable }, n)
            : null;

        bool Number(string group, out int value)
        {
            value = 0;
            return !match.Groups[group].Success || int.TryParse(match.Groups[group].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }
    }

    public static ReleaseVersion Parse(string? text) => TryParse(text)
        ?? throw new ScrivenerException($"„{text}” nie jest numerem wersji. Przykłady: 1.2.0, 1.2.0-rc.1, 1.2.1-dev.3.");

    /// <summary>Najniższy rodzaj wydań, o których ma mówić kanał: stable, rc (także stabilne) albo dev (wszystkie).</summary>
    public static ReleaseKind ParseChannel(string? channel) => channel?.Trim().ToLowerInvariant() switch
    {
        null or "" or "stable" => ReleaseKind.Stable,
        "rc" => ReleaseKind.Rc,
        "dev" => ReleaseKind.Dev,
        _ => throw new ScrivenerException($"Nieznany kanał aktualizacji „{channel}”. Dozwolone: stable, rc, dev."),
    };

    public int CompareTo(ReleaseVersion? other) => other is null
        ? 1
        : (Major, Minor, Patch, Kind, Number).CompareTo((other.Major, other.Minor, other.Patch, other.Kind, other.Number));

    public bool IsNewerThan(ReleaseVersion other) => CompareTo(other) > 0;

    public override string ToString() => Kind switch
    {
        ReleaseKind.Local => "lokalna",
        ReleaseKind.Stable => $"{Major}.{Minor}.{Patch}",
        ReleaseKind.Rc => $"{Major}.{Minor}.{Patch}-rc.{Number}",
        _ => $"{Major}.{Minor}.{Patch}-dev.{Number}",
    };

    [GeneratedRegex(@"^v?(?<major>[0-9]+)\.(?<minor>[0-9]+)\.(?<patch>[0-9]+)(-(?<kind>rc|dev)\.(?<n>[0-9]+))?(\+.*)?$", RegexOptions.ExplicitCapture)]
    private static partial Regex Pattern();
}
