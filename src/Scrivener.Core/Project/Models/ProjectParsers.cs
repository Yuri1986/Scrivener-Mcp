using System.IO.Abstractions;

using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Text.Abstractions;

namespace Scrivener.Core.Project.Models;

/// <summary>The parsers an open project reads its files with.</summary>
public sealed record ProjectParsers(
    IScrivxParser Scrivx, ISnapshotIndexParser Snapshots, IRtfDocumentReader Rtf, ICommentsParser Comments, IXmlLoader Xml, ITextStatistics Statistics,
    ISharedFileReader Files, IPause Pause, IFileSystem FileSystem);