using Scrivener.Tests.Common.Time.Services;

namespace Scrivener.Tests.Integration.Writing;

public abstract class ProjectEditorTestBase : WritableProjectTestBase
{
    protected ProjectEditorTestBase()
        : base(new FixedClock())
    {
    }

    protected string[] Scrivx() => File.ReadAllText(Fixture.ScrivxPath).Split('\n');

    /// <summary>Lines of .scrivx added and removed by an operation, without dates and ModID.</summary>
    protected (string[] Removed, string[] Added) Diff(Action action)
    {
        var before = Scrivx();
        action();
        var after = Scrivx();
        return (Missing(before, after), Missing(after, before));

        static string[] Missing(string[] source, string[] other)
        {
            var rest = other.ToList();
            return [.. source.Where(l => !rest.Remove(l) && !l.Contains("Modified=", StringComparison.Ordinal))];
        }
    }
}