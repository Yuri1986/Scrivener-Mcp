using Scrivener.Core.Configuration.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;
using Scrivener.Tests.Common.Time.Services;

namespace Scrivener.Tests.Integration.Writing;

public abstract class ProjectEditorTestBase : IDisposable
{
    protected TestProject Fixture { get; } = new();
    protected ProjectWriter Writer { get; }

    protected ProjectEditor Editor { get; }

    protected ScrivenerProject Opened { get; }

    protected ProjectEditorTestBase()
    {
        var options = new ServerOptions { ProjectRoots = [Fixture.Root], AllowWrites = true, BackupDirectory = Path.Combine(Fixture.Root, "backups") };
        var services = new TestServices(options, clock: new FixedClock());
        Writer = services.Get<ProjectWriter>();
        Editor = services.Get<ProjectEditor>();
        Opened = Fixture.Open();
    }

    public void Dispose()
    {
        Fixture.Dispose();
        GC.SuppressFinalize(this);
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