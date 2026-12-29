using System.IO.Abstractions;

using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

/// <summary>Finds the file from which a new RTF file takes its font and page, so that it looks like the rest of the project.</summary>
public sealed class RtfTemplates
{
    private static readonly string[] NoteFiles = ["notes.rtf", "content.rtf"];
    private static readonly string[] PageFiles = ["content.rtf"];

    private readonly IScrivenerIds _ids;
    private readonly IFileSystem _fileSystem;

    public RtfTemplates(IScrivenerIds ids, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _ids = ids;
        _fileSystem = fileSystem;
    }

    /// <summary>The template for the notes of a document: its own files first, then those of the other documents.</summary>
    public byte[]? ForNotes(ScrivenerProject project, ChangePlan plan, BinderItem item)
    {
        ArgumentNullException.ThrowIfNull(project);

        return Find(project, plan, project.Items().Prepend(item), NoteFiles);
    }

    /// <summary>The template for the content of a new page.</summary>
    public byte[]? ForPage(ScrivenerProject project, ChangePlan plan)
    {
        ArgumentNullException.ThrowIfNull(project);

        return Find(project, plan, project.Items(), PageFiles);
    }

    /// <summary>The first file that exists, in the order of names and then of the items.</summary>
    private byte[]? Find(ScrivenerProject project, ChangePlan plan, IEnumerable<BinderItem> items, string[] fileNames)
    {
        var candidates = items.Where(i => _ids.IsValid(i.Id)).ToList();
        return fileNames
            .SelectMany(name => candidates.Select(i => i.DataFile(name)))
            .Where(path => _fileSystem.File.Exists(project.FullPath(path)))
            .Select(plan.Read)
            .FirstOrDefault();
    }
}