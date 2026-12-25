using System.IO.Abstractions;

using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

public sealed class EditPlans : IEditPlans
{
    private readonly ProjectWriter _writer;
    private readonly TimeProvider _clock;
    private readonly IScrivenerXml _xml;
    private readonly IEditText _text;

    private readonly IFileSystem _fileSystem;

    public EditPlans(ProjectWriter writer, TimeProvider clock, IScrivenerXml xml, IEditText text, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(xml);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(fileSystem);

        _fileSystem = fileSystem;
        _writer = writer;
        _clock = clock;
        _xml = xml;
        _text = text;
    }

    public ChangeEntry? Write(ScrivenerProject project, ChangeRequest request, Action<ChangePlan> plan)
    {
        _text.VerifyCharacters(request.After ?? "");
        return _writer.Apply(project, request, plan);
    }

    public EditResult Apply(
        ScrivenerProject project, BinderItem item, string tool, WriteOperation operation, string field, string before, string after, Action<ChangePlan> plan)
    {
        var entry = Write(project, new ChangeRequest(tool, operation, item.Id, item.Path, field, before, after), plan);
        return new EditResult(item.Path, field, before, after, entry, []);
    }

    public EditResult EditBinder(
        ScrivenerProject project, BinderItem item, string tool, string field, string before, string after, Action<ScrivxEditor> edit)
    {
        // The same state must not change the file merely through a new modification date.
        return before == after
            ? new EditResult(item.Path, field, before, after, null, [])
            : Apply(project, item, tool, WriteOperation.SetMetadata, field, before, after, plan =>
            {
                var path = Path.GetFileName(project.ScrivxPath);
                var editor = Binder(plan, path);
                edit(editor);
                editor.Touch(item.Id, _clock.GetLocalNow());
                plan.Write(path, editor.ToBytes());
            });
    }

    public ScrivxEditor Binder(ChangePlan plan, string scrivxName) => new(plan.Read(scrivxName)!, _xml);

    /// <summary>File from which a new RTF takes its font and page: the first existing one, in the order of names and then of the binder.</summary>
    public byte[]? Template(ScrivenerProject project, ChangePlan plan, BinderItem? item, string[] fileNames)
    {
        var candidates = (item is null ? project.Items() : project.Items().Prepend(item)).Where(i => Guid.TryParseExact(i.Id, "D", out _)).ToList();
        return fileNames
            .SelectMany(name => candidates.Select(i => i.DataFile(name)))
            .Where(path => _fileSystem.File.Exists(Path.Combine([project.DirectoryPath, .. path.Split('/')])))
            .Select(plan.Read)
            .FirstOrDefault();
    }
}