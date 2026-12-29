using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Project.Abstractions;
using Scrivener.Mcp.DependencyInjection;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Common.Composition.Services;

/// <summary>
/// The server's services as the server itself composes them, with the given options. Scrivener counts as closed unless a test says otherwise.
/// </summary>
public sealed class TestServices
{
    private readonly ServiceProvider _provider;

    public TestServices(
        ServerOptions options, IFileWriter? files = null, IScrivenerProcessDetector? processes = null, TimeProvider? clock = null, IDurableFiles? records = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton(Options.Create(options));
        services.AddLogging();
        services.AddScrivenerServices(new StartupServices());
        services.Replace(ServiceDescriptor.Singleton(processes ?? new FakeProcessDetector(false)));
        if (files is not null)
        {
            services.Replace(ServiceDescriptor.Singleton(files));
        }

        if (clock is not null)
        {
            services.Replace(ServiceDescriptor.Singleton(clock));
        }

        if (records is not null)
        {
            services.Replace(ServiceDescriptor.Singleton(records));
        }

        _provider = services.BuildServiceProvider();
    }

    public T Get<T>()
        where T : notnull => _provider.GetRequiredService<T>();
}