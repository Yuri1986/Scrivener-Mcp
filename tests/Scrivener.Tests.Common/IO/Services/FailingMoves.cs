using System.IO.Abstractions;

namespace Scrivener.Tests.Common.IO.Services;

/// <summary>The real file system, except that the first moves to one file name fail, as when another program holds that name.</summary>
public sealed class FailingMoves : FileSystem
{
    /// <param name="destination">The file name, without a folder, that cannot be taken.</param>
    /// <param name="times">How many moves to it fail before they work again.</param>
    public FailingMoves(string destination, int times) => File = new Files(this, destination, times);

    public override IFile File { get; }

    private sealed class Files : FileWrapper
    {
        private readonly string _destination;
        private int _left;

        public Files(IFileSystem fileSystem, string destination, int times)
            : base(fileSystem)
        {
            _destination = destination;
            _left = times;
        }

        public override void Move(string sourceFileName, string destFileName)
        {
            Refuse(destFileName);
            base.Move(sourceFileName, destFileName);
        }

        public override void Move(string sourceFileName, string destFileName, bool overwrite)
        {
            Refuse(destFileName);
            base.Move(sourceFileName, destFileName, overwrite);
        }

        private void Refuse(string destination)
        {
            if (System.IO.Path.GetFileName(destination) == _destination && _left > 0)
            {
                _left--;

                // Not a lock that may pass, so the installer does not wait for it.
                throw new PathTooLongException($"The name {_destination} cannot be taken.");
            }
        }
    }
}