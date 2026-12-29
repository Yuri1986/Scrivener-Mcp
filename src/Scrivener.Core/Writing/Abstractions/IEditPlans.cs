using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Models;
using Scrivener.Core.Writing.Services;

namespace Scrivener.Core.Writing.Abstractions;

/// <summary>The way of an edit to the writer, and to the binder file inside a plan.</summary>
public interface IEditPlans
{
    /// <summary>Performs a change through <see cref="ProjectWriter"/>. Returns <c>null</c> when the plan changes nothing.</summary>
    ChangeEntry? Write(ScrivenerProject project, ChangeRequest request, Action<ChangePlan> plan);

    /// <summary>Plans a change of the binder file: runs <paramref name="edit"/> on it, then marks the document as modified at <paramref name="time"/>.</summary>
    void EditBinder(ScrivenerProject project, ChangePlan plan, string documentId, DateTimeOffset time, Action<ScrivxEditor> edit);
}