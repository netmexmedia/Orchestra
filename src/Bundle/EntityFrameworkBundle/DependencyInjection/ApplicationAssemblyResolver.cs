using System.Reflection;

namespace Orchestra.Bundle.EntityFrameworkBundle.DependencyInjection;

internal static class ApplicationAssemblyResolver
{
    private static readonly string[] IgnoredPrefixes =
    [
        "System",
        "Microsoft",
        "Orchestra.",
        "YamlDotNet",
        "Fluid"
    ];

    public static IReadOnlyList<Assembly> GetApplicationAssemblies()
        => AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic &&
                        a.GetName().Name is { } name &&
                        !IgnoredPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
            .ToList();
}