using Scrivener.Core.Project.Services;

namespace Scrivener.Core.Writing.Abstractions;

/// <summary>The files a change reads and writes, in the project or in the wiki.</summary>
public interface IChangeFiles
{
    /// <summary>The full path of a file named as in a change; a wiki file carries the wiki prefix.</summary>
    string FullPath(ScrivenerProject project, string relative);

    /// <summary>The content of a file; <c>null</c> when it does not exist.</summary>
    byte[]? ReadOrNull(string path);

    /// <summary>The hash the journal keeps for a file's content; <c>null</c> for a file that does not exist.</summary>
    string? Hash(byte[]? content);

    /// <summary>Writes the content, or deletes the file when the content is <c>null</c>.</summary>
    void Put(string path, byte[]? content);
}