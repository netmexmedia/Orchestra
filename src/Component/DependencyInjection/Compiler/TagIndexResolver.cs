using System.Globalization;
using System.Reflection;

namespace Orchestra.Component.DependencyInjection.Compiler;

internal static class TagIndexResolver
{
    public static bool IsExcluded(ServiceDefinition def, string[] exclude)
    {
        if (exclude.Length == 0)
            return false;

        return exclude.Any(ex =>
            string.Equals(ex, def.ImplementationType.FullName, StringComparison.Ordinal) ||
            string.Equals(ex, def.ImplementationType.Name, StringComparison.Ordinal) ||
            string.Equals(ex, def.ServiceType.FullName, StringComparison.Ordinal) ||
            string.Equals(ex, def.ServiceType.Name, StringComparison.Ordinal));
    }

    public static int ResolveTagPriority(ServiceDefinition def, ServiceTag tag, string? defaultPriorityMethod)
    {
        if (tag.Attributes.TryGetValue(ServiceTagAttributes.Priority, out var rawPriority) && rawPriority is not null)
            return Convert.ToInt32(rawPriority, CultureInfo.InvariantCulture);

        if (!string.IsNullOrWhiteSpace(defaultPriorityMethod))
        {
            var method = def.ImplementationType.GetMethod(
                defaultPriorityMethod,
                BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            if (method is not null && method.GetParameters().Length == 0)
            {
                var result = method.Invoke(null, null);
                if (result is not null)
                    return Convert.ToInt32(result, CultureInfo.InvariantCulture);
            }
        }

        return 0;
    }

    public static string ResolveTagIndex(
        ServiceDefinition def,
        ServiceTag tag,
        string? indexAttribute,
        string? defaultIndexMethod)
    {
        var attrName = indexAttribute ?? ServiceTagAttributes.Key;
        if (tag.Attributes.TryGetValue(attrName, out var rawKey) && rawKey is not null)
            return rawKey.ToString()!;

        if (indexAttribute is null && tag.Attributes.TryGetValue(ServiceTagAttributes.Index, out var rawIndex) && rawIndex is not null)
            return rawIndex.ToString()!;

        return ResolveStaticStringMember(def.ImplementationType, defaultIndexMethod) ?? def.ImplementationType.Name;
    }

    public static string? ResolveStaticStringMember(Type type, string? memberName)
    {
        if (string.IsNullOrWhiteSpace(memberName))
            return null;

        var method = type.GetMethod(memberName, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        if (method is not null && method.GetParameters().Length == 0)
            return method.Invoke(null, null)?.ToString();

        var prop = type.GetProperty(memberName, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        return prop?.GetValue(null)?.ToString();
    }

    public static bool IsSupportedDictionaryType(Type type, out Type? valueType)
    {
        valueType = null;
        if (!type.IsGenericType)
            return false;

        var genericDef = type.GetGenericTypeDefinition();
        var args = type.GetGenericArguments();
        if (args[0] != typeof(string))
            return false;

        if (genericDef == typeof(IReadOnlyDictionary<,>)
            || genericDef == typeof(IDictionary<,>)
            || genericDef == typeof(Dictionary<,>))
        {
            valueType = args[1];
            return true;
        }

        return false;
    }

    public static Type? GetEnumerableElementType(Type type)
    {
        if (type.IsArray)
            return type.GetElementType();

        if (!type.IsGenericType)
            return null;

        var genericDef = type.GetGenericTypeDefinition();
        if (genericDef == typeof(IEnumerable<>)
            || genericDef == typeof(IReadOnlyList<>)
            || genericDef == typeof(IReadOnlyCollection<>)
            || genericDef == typeof(IList<>)
            || genericDef == typeof(ICollection<>)
            || genericDef == typeof(List<>))
        {
            return type.GetGenericArguments()[0];
        }

        return null;
    }
}
