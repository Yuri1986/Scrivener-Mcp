using System.IO.Abstractions;
using System.Security.Cryptography;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.IO.Services;
using Scrivener.Core.Project.Services;

namespace Scrivener.Core.Writing.Services;

/// <summary>The files a change reads and writes, in the project or in the wiki.</summary>
public sealed class ChangeFiles
{
    private readonly ServerOptions _options;
    private readonly IFileWriter _files;
    private readonly ISharedFileReader _shared;
    private readonly WikiPaths _wikiPaths;

    private readonly IFileSystem _fileSystem;

    public ChangeFiles(ServerOptions options, IFileWriter files, ISharedFileReader shared, WikiPaths wikiPaths, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(shared);
        ArgumentNullException.ThrowIfNull(wikiPaths);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _fileSystem = fileSystem;
        _options = options;
        _files = files;
        _shared = shared;
        _wikiPaths = wikiPaths;
    }

    /// <summary>The full path of a file named as in a change; a wiki file carries the wiki prefix.</summary>
    public string FullPath(ScrivenerProject project, string relative)
    {
        return !relative.StartsWith(WikiPaths.Prefix, StringComparison.Ordinal)
            ? project.FullPath(relative)
            : string.IsNullOrWhiteSpace(_options.WikiRoot)
            ? throw new ScrivenerException("This change concerns the wiki, but WikiRoot is not set.")
            : _wikiPaths.Locate(_options.WikiRoot, relative[WikiPaths.Prefix.Length..]);
    }

    /// <summary>The content of a file; <c>null</c> when it does not exist.</summary>
    public byte[]? ReadOrNull(string path) => _fileSystem.File.Exists(path) ? _shared.ReadAllBytes(path) : null;

    /// <summary>The hash the journal keeps for a file's content; <c>null</c> for a file that does not exist.</summary>
    public string? Hash(byte[]? content) => content is null ? null : Convert.ToHexStringLower(SHA256.HashData(content));

    /// <summary>Writes the content, or deletes the file when the content is <c>null</c>.</summary>
    public void Put(string path, byte[]? content)
    {
        if (content is not null)
        {
            // A new article may go to a new wiki folder. After an undo the empty folder stays.
            _fileSystem.Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            _files.Write(path, content);
        }
        else if (_fileSystem.File.Exists(path))
        {
            _files.Delete(path);
        }
    }
}