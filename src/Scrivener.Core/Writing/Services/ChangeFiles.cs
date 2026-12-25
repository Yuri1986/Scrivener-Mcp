using System.IO.Abstractions;
using System.Security.Cryptography;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.IO.Services;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Abstractions;

namespace Scrivener.Core.Writing.Services;

public sealed class ChangeFiles : IChangeFiles
{
    private readonly ServerOptions _options;
    private readonly IFileWriter _files;
    private readonly ISharedFileReader _shared;
    private readonly IWikiPaths _wikiPaths;

    private readonly IFileSystem _fileSystem;

    public ChangeFiles(ServerOptions options, IFileWriter files, ISharedFileReader shared, IWikiPaths wikiPaths, IFileSystem fileSystem)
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

    public string FullPath(ScrivenerProject project, string relative)
    {
        return !relative.StartsWith(WikiPaths.Prefix, StringComparison.Ordinal)
            ? Path.Combine([project.DirectoryPath, .. relative.Split('/')])
            : string.IsNullOrWhiteSpace(_options.WikiRoot)
            ? throw new ScrivenerException("This change concerns the wiki, but WikiRoot is not set.")
            : _wikiPaths.Locate(_options.WikiRoot, relative[WikiPaths.Prefix.Length..]);
    }

    public byte[]? ReadOrNull(string path) => _fileSystem.File.Exists(path) ? _shared.ReadAllBytes(path) : null;

    public string? Hash(byte[]? content) => content is null ? null : Convert.ToHexStringLower(SHA256.HashData(content));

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