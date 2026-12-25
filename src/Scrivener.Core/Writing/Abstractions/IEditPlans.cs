using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Models;
using Scrivener.Core.Writing.Services;

namespace Scrivener.Core.Writing.Abstractions;

/// <summary>What every edit shares: the way to the writer, the binder file and the template of a new RTF file.</summary>
public interface IEditPlans
{
    /// <summary>Performs a change through <see cref="ProjectWriter"/>. Returns <c>null</c> when the plan changes nothing.</summary>
    ChangeEntry? Write(ScrivenerProject project, ChangeRequest request, Action<ChangePlan> plan);

    /// <summary>Performs a change of one field of a document.</summary>
    EditResult Apply(
        ScrivenerProject project, BinderItem item, string tool, WriteOperation operation, string field, string before, string after, Action<ChangePlan> plan);

    /// <summary>Changes the document's entry in the binder. The same state changes nothing.</summary>
    EditResult EditBinder(
        ScrivenerProject project, BinderItem item, string tool, string field, string before, string after, Action<ScrivxEditor> edit);

    /// <summary>The editor of the binder file as the plan has it now.</summary>
    ScrivxEditor Binder(ChangePlan plan, string scrivxName);

    /// <summary>File from which a new RTF takes its font and page: the first existing one, in the order of names and then of the binder.</summary>
    byte[]? Template(ScrivenerProject project, ChangePlan plan, BinderItem? item, string[] fileNames);
}