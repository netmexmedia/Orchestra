using System.Collections;
using System.Reflection;
using System.Text.Json;
using Orchestra.Component.Serializer.Exception;
using Orchestra.Contracts.Serializer;

namespace Orchestra.Component.Serializer;

public class GroupAwareJsonSerializer : ISerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public string Serialize(object? data, IReadOnlyCollection<string>? groups = null)
    {
        if (data is null)
            return SerializerConstants.NullJsonLiteral;

        try
        {
            if (groups is null || groups.Count == 0)
                return JsonSerializer.Serialize(data, JsonOptions);

            var normalized = Normalize(data, groups, new HashSet<object>(ReferenceEqualityComparer.Instance));
            return JsonSerializer.Serialize(normalized, JsonOptions);
        }
        catch (System.Exception ex) when (ex is not ISerializerException)
        {
            throw new SerializationException($"Failed to serialize object of type \"{data.GetType().FullName}\".", ex);
        }
    }

    public T? Deserialize<T>(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new SerializationException("Cannot deserialize an empty JSON payload.");

        try
        {
            return JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new SerializationException($"Failed to deserialize JSON into \"{typeof(T).FullName}\": {ex.Message}", ex);
        }
    }

    private static object? Normalize(object? value, IReadOnlyCollection<string> activeGroups, HashSet<object> visited)
    {
        if (value is null)
            return null;

        var type = value.GetType();

        if (type.IsPrimitive ||
            value is string or decimal or DateTime or DateTimeOffset or DateOnly or TimeOnly or Guid ||
            type.IsEnum)
        {
            return value;
        }

        if (!type.IsValueType && !visited.Add(value))
            return null;

        try
        {
            if (value is IDictionary dictionary)
            {
                var dictResult = new Dictionary<string, object?>();
                foreach (DictionaryEntry entry in dictionary)
                {
                    if (entry.Key is not null)
                        dictResult[entry.Key.ToString()!] = Normalize(entry.Value, activeGroups, visited);
                }
                return dictResult;
            }

            if (value is IEnumerable enumerable)
            {
                var list = new List<object?>();
                foreach (var item in enumerable)
                    list.Add(Normalize(item, activeGroups, visited));

                return list;
            }

            var result = new Dictionary<string, object?>();
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length > 0)
                    continue;

                var groupAttr = prop.GetCustomAttribute<GroupsAttribute>();
                if (groupAttr is null || !groupAttr.Groups.Any(g => activeGroups.Contains(g, StringComparer.OrdinalIgnoreCase)))
                    continue;

                var camelName = char.ToLowerInvariant(prop.Name[0]) + prop.Name[1..];
                var propValue = prop.GetValue(value);
                result[camelName] = Normalize(propValue, activeGroups, visited);
            }

            return result;
        }
        finally
        {
            if (!type.IsValueType)
                visited.Remove(value);
        }
    }
}
