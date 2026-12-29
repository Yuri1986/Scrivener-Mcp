using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

/// <summary>The way of an edit to the writer, and to the binder file inside a plan.</summary>
public sealed class EditPlans
{
    private readonly ProjectWriter _writer;
    private readonly ScrivenerXml _xml;
    private readonly EditText _text;
    private readonly ScrivenerIds _ids;

    public EditPlans(ProjectWriter writer, ScrivenerXml xml, EditText text, ScrivenerIds ids)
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

    /// <summary>Performs a change through <see cref="ProjectWriter"/>. Returns <c>null</c> when the plan changes nothing.</summary>
    public ChangeEntry? Write(ScrivenerProject project, ChangeRequest request, Action<ChangePlan> plan)
    {
        ArgumentNullException.ThrowIfNull(request);

        _text.VerifyCharacters(request.After ?? "");
        return _writer.Apply(project, request, plan);
    }

    /// <summary>Plans a change of the binder file: runs <paramref name="edit"/> on it, then marks the document as modified at <paramref name="time"/>.</summary>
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