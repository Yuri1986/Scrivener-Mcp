using System.Reflection;

using Scrivener.Mcp.Updates.Abstractions;

namespace Scrivener.Mcp.Updates.Services;

internal sealed class AssemblyPreloader : IAssemblyPreloader
{
    public void Preload()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<Assembly>([typeof(AssemblyPreloader).Assembly]);
        while (queue.TryDequeue(out var assembly))
        {
            foreach (var name in assembly.GetReferencedAssemblies().Where(n => seen.Add(n.Name!)))
            {
                try
                {
                    queue.Enqueue(Assembly.Load(name));
                }
                catch (Exception e) when (e is IOException or BadImageFormatException)
                {
                    // A library that is missing now will be missing later too.
                }
            }
        }
    }
}