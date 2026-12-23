using System.Collections;
using System.Reflection;
using System.Text.Json;
using Orchestra.Contracts.Serializer;

namespace Orchestra.Component.Serializer;

public class GroupAwareJsonSerializer : ISerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public string Serialize(object? data, IReadOnlyCollection<string>? groups = null)
    {
        if (data is null)
            return "null";

        if (groups is null || groups.Count == 0)
            return JsonSerializer.Serialize(data, JsonOptions);

        var normalized = Normalize(data, groups, new HashSet<object>(ReferenceEqualityComparer.Instance));
        return JsonSerializer.Serialize(normalized, JsonOptions);
    }

    private static object? Normalize(object? value, IReadOnlyCollection<string> activeGroups, HashSet<object> visited)
    {
        if (value is null)
            return null;

        var type = value.GetType();

        // Primitives, strings, dates, GUIDs, enums serialize directly
        if (type.IsPrimitive || value is string or decimal or DateTime or DateTimeOffset or Guid || type.IsEnum)
            return value;

        // Guard against circular references
        if (!type.IsValueType && !visited.Add(value))
            return null;

        // Handle collections/arrays
        if (value is IEnumerable enumerable && value is not IDictionary)
        {
            var list = new List<object?>();
            foreach (var item in enumerable)
                list.Add(Normalize(item, activeGroups, visited));

            if (!type.IsValueType) visited.Remove(value);
            return list;
        }

        // Normalize object properties matching activeGroups
        var result = new Dictionary<string, object?>();
        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!prop.CanRead) continue;

            var groupAttr = prop.GetCustomAttribute<GroupsAttribute>();
            if (groupAttr is null || !groupAttr.Groups.Any(g => activeGroups.Contains(g, StringComparer.OrdinalIgnoreCase)))
                continue;

            var camelName = char.ToLowerInvariant(prop.Name[0]) + prop.Name[1..];
            var propValue = prop.GetValue(value);
            result[camelName] = Normalize(propValue, activeGroups, visited);
        }

        if (!type.IsValueType) visited.Remove(value);
        return result;
    }
}
