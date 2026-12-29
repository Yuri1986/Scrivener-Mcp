using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

public sealed class EditPlans : IEditPlans
{
    private readonly ProjectWriter _writer;
    private readonly IScrivenerXml _xml;
    private readonly IEditText _text;
    private readonly IScrivenerIds _ids;

    public EditPlans(ProjectWriter writer, IScrivenerXml xml, IEditText text, IScrivenerIds ids)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(xml);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(ids);

        _writer = writer;
        _xml = xml;
        _text = text;
        _ids = ids;
    }

    public ChangeEntry? Write(ScrivenerProject project, ChangeRequest request, Action<ChangePlan> plan)
    {
        ArgumentNullException.ThrowIfNull(request);

        _text.VerifyCharacters(request.After ?? "");
        return _writer.Apply(project, request, plan);
    }

    public void EditBinder(ScrivenerProject project, ChangePlan plan, string documentId, DateTimeOffset time, Action<ScrivxEditor> edit)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(edit);

        var path = Path.GetFileName(project.ScrivxPath);
        var editor = new ScrivxEditor(plan.Read(path)!, _xml, _ids);
        edit(editor);
        editor.Touch(documentId, time);
        plan.Write(path, editor.ToBytes());
    }
}