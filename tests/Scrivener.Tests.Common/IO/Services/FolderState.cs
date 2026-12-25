using System.Security.Cryptography;

namespace Scrivener.Tests.Common.IO.Services;

/// <summary>The content of folders at one moment, by full path, for "nothing changed" and "undo restored every byte" assertions.</summary>
public static class FolderState
{
    /// <summary>A hash of every file, and an entry for every directory, so an added or removed empty directory counts as a change.</summary>
    public static Dictionary<string, string> Of(params string[] folders) => folders
        .SelectMany(f => Directory.EnumerateFileSystemEntries(f, "*", SearchOption.AllDirectories))
        .ToDictionary(e => e, e => File.Exists(e) ? Hash(e) : "directory");

    /// <summary>A hash of every file; directories are not compared.</summary>
    public static Dictionary<string, string> OfFiles(params string[] folders) => folders
        .SelectMany(f => Directory.EnumerateFiles(f, "*", SearchOption.AllDirectories))
        .ToDictionary(f => f, Hash);

    private static string Hash(string file) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));
}