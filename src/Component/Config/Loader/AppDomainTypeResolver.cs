using System.Collections.Concurrent;
using System.Reflection;
using Orchestra.Component.Config.Definition;
using Orchestra.Contracts.Config;

namespace Orchestra.Component.Config.Loader;

public sealed class AppDomainTypeResolver : ITypeResolver
{
    private static readonly ConcurrentDictionary<string, byte> AttemptedAssemblies = new(StringComparer.OrdinalIgnoreCase);

    public Type? Resolve(string fullTypeName)
    {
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
            if (!AttemptedAssemblies.TryAdd(name, 0))
                continue;

            try
            {
                if (!AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == name))
                    Assembly.Load(new AssemblyName(name));
            }
            catch
            {
                // Ignore any unavailable assembly
            }
        }
    }
}