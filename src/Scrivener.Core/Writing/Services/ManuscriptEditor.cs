using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

/// <summary>Changes the text of the author's documents in the manuscript. Each change goes through <see cref="ProjectWriter"/>.</summary>
public sealed class ManuscriptEditor
{
    private readonly WritePolicy _policy;
    private readonly IEditPlans _plans;
    private readonly IRtfTextEditor _rtf;
    private readonly TimeProvider _clock;

    public ManuscriptEditor(WritePolicy policy, IEditPlans plans, IRtfTextEditor rtf, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(rtf);
        ArgumentNullException.ThrowIfNull(clock);

        _policy = policy;
        _plans = plans;
        _rtf = rtf;
        _clock = clock;
    }

    /// <summary>Replaces a passage that occurs once in a document of the manuscript. The formatting around it stays.</summary>
    /// <param name="project">Project.</param>
    /// <param name="document">UUID, title or path.</param>
    /// <param name="find">Plain text of the passage.</param>
    /// <param name="replace">New plain text of the passage.</param>
    /// <returns>The changed paragraphs as Markdown, so that formatting and comments next to the change can be checked.</returns>
    public EditResult Edit(ScrivenerProject project, string document, string find, string replace)
    {
        var item = project.Find(document);
        _policy.DemandManuscriptEdits(item);
        var before = Paragraphs(project, item);
        var result = _plans.Apply(project, item, "edit_manuscript", WriteOperation.EditManuscript, "text", find, replace, plan =>
        {
            var path = item.DataFile("content.rtf");
            var current = plan.Read(path) ?? throw new ScrivenerException($"“{item.Title}” has no text yet. Write the first words in Scrivener.");
            var edited = _rtf.Replace(current, find, replace);
            if (edited.AsSpan().SequenceEqual(current))
            {
                return;
            }

            plan.Write(path, edited);
            var scrivx = Path.GetFileName(project.ScrivxPath);
            var editor = _plans.Binder(plan, scrivx);
            editor.Touch(item.Id, _clock.GetLocalNow());
            plan.Write(scrivx, editor.ToBytes());
        });
        var after = Paragraphs(project, item);
        return result with { Before = Different(before, after), After = Different(after, before) };
    }

    private static string[] Paragraphs(ScrivenerProject project, BinderItem item) => project.ReadContent(item).ToMarkdown(project.ReadComments(item)).Split('\n');

    /// <summary>The part of <paramref name="lines"/> between the beginning and the end that both versions share.</summary>
    private static string Different(string[] lines, string[] other)
    {
        var start = lines.Zip(other).TakeWhile(p => p.First == p.Second).Count();
        var end = lines.Skip(start).Reverse().Zip(other.Skip(start).Reverse()).TakeWhile(p => p.First == p.Second).Count();
        return string.Join('\n', lines[start..^end]).Trim('\n');
    }
}