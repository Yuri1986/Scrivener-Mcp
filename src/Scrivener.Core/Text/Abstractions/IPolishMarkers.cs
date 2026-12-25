namespace Scrivener.Core.Text.Abstractions;

/// <summary>The markers that versions up to 1.0.0-rc.1 wrote in Polish and that existing projects and articles still hold.</summary>
public interface IPolishMarkers
{
    /// <summary>The text with the Polish markers replaced by today's English ones, so that both compare as equal.</summary>
    string ToEnglish(string markdown);
}