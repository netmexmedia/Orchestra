using System.Collections.Concurrent;
using System.Reflection;
using Orchestra.Component.Config.Definition;
using Orchestra.Contracts.Config;

namespace Orchestra.Component.Config.Loader;

public sealed class AppDomainTypeResolver : ITypeResolver
{
    private static readonly ConcurrentDictionary<string, Lazy<Assembly?>> LoadedAssemblies = new(StringComparer.OrdinalIgnoreCase);

    public Type? Resolve(string fullTypeName)
    {
        if (string.IsNullOrWhiteSpace(fullTypeName))
            return null;

        EnsureOrchestraAssembliesLoaded();

        return AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType(fullTypeName, throwOnError: false))
            .FirstOrDefault(t => t is not null);
    }

    private static void EnsureOrchestraAssembliesLoaded()
    {
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (AppContext.GetData(ConfigKeys.TrustedPlatformAssembliesDataKey) is string tpa)
        {
            foreach (var path in tpa.Split(Path.PathSeparator))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                if (name.StartsWith(ConfigKeys.OrchestraAssemblyPrefix, StringComparison.OrdinalIgnoreCase))
                    candidates.Add(name);
            }
        }

        if (Directory.Exists(AppContext.BaseDirectory))
        {
            foreach (var dll in Directory.GetFiles(AppContext.BaseDirectory, ConfigKeys.OrchestraAssemblySearchPattern))
                candidates.Add(Path.GetFileNameWithoutExtension(dll));
        }

        foreach (var name in candidates)
        {
            var lazy = LoadedAssemblies.GetOrAdd(
                name,
                static assemblyName => new Lazy<Assembly?>(() =>
                {
                    try
                    {
                        return AppDomain.CurrentDomain.GetAssemblies()
                                   .FirstOrDefault(a => string.Equals(a.GetName().Name, assemblyName, StringComparison.OrdinalIgnoreCase))
                               ?? Assembly.Load(new AssemblyName(assemblyName));
                    }
                    catch
                    {
                        return null;
                    }
                }));

            _ = lazy.Value;
        }
    }
}
