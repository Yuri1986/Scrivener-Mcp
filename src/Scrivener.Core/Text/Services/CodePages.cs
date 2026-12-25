using System.Text;

using Scrivener.Core.Text.Abstractions;

namespace Scrivener.Core.Text.Services;

/// <summary>
/// Registers <see cref="CodePagesEncodingProvider"/> to decode RTF saved in Windows code pages
/// (e.g. 1250, 1252). Registering the same provider again changes nothing, so any number of instances may exist.
/// </summary>
public sealed class CodePages : ICodePages
{
    public CodePages() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public Encoding EncodingOf(int codePage) => Encoding.GetEncoding(codePage);
}