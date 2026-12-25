namespace Scrivener.Wiki.Storage.Abstractions;

public interface IYamlText
{
    /// <summary>Text in JSON quotes is also valid YAML. Ordinary words stay without them.</summary>
    string Scalar(string value);
}