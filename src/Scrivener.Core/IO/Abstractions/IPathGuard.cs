namespace Scrivener.Core.IO.Abstractions;

/// <summary>Answers where a path lies. Both paths are full paths.</summary>
public interface IPathGuard
{
    /// <summary>Whether two full paths are the same by their text, the way the file system of this computer compares names.</summary>
    bool Same(string a, string b);

    /// <summary>Whether the path lies in the directory after links and junctions on the way are resolved.</summary>
    bool IsReallyInside(string path, string root);

    /// <summary>Whether the path lies in the directory by its text alone.</summary>
    bool IsInside(string path, string root);

    /// <summary>Whether the path lies in a folder that OneDrive or Dropbox syncs.</summary>
    bool IsSynchronized(string path);
}