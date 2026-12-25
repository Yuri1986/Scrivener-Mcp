namespace Scrivener.Core.IO.Abstractions;

/// <summary>Answers where a path lies. Both paths are full paths.</summary>
public interface IPathGuard
{
    /// <summary>Whether the path lies in the directory after links and junctions on the way are resolved.</summary>
    bool IsReallyInside(string path, string root);

    /// <summary>Whether the path lies in the directory by its text alone.</summary>
    bool IsInside(string path, string root);

    /// <summary>Whether the path lies in a folder that OneDrive or Dropbox syncs.</summary>
    bool IsSynchronized(string path);
}