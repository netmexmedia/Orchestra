using System.Collections;
using System.Globalization;
using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Normalizer;

public sealed class ArrayDenormalizer : AbstractNormalizer
{
    public override IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format)
        => new Dictionary<Type, bool> { [typeof(IEnumerable)] = false };

    public override bool SupportsNormalization(object? data, string? format = null, SerializationContext? context = null)
        => data is IEnumerable and not string and not byte[];

    public override object? Normalize(object? data, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return null;

        if (data is IDictionary dict)
        {
            var normalizedDict = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (DictionaryEntry entry in dict)
            {
                if (entry.Key is null)
                    continue;

                var key = Convert.ToString(entry.Key, CultureInfo.InvariantCulture)!;
                var val = Normalizer is not null
                    ? Normalizer.Normalize(entry.Value, format, context)
                    : entry.Value;

                if (context?.SkipNullValues == true && val is null)
                    continue;

                normalizedDict[key] = val;
            }
            return normalizedDict;
        }

        if (data is IEnumerable enumerable and not string)
        {
            var list = new List<object?>();
            foreach (var item in enumerable)
            {
                var normalizedItem = Normalizer is not null
                    ? Normalizer.Normalize(item, format, context)
                    : item;
                list.Add(normalizedItem);
            }
            return list;
        }

        throw NotNormalizableValueException.CreateForUnexpectedDataType("Expected an enumerable or dictionary.", data, [nameof(IEnumerable)]);
    }

    public override bool SupportsDenormalization(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        if (type == typeof(string) || type == typeof(byte[]))
            return false;

        if (type.IsArray)
            return true;

        if (TryGetDictionaryTypes(type, out _, out _))
            return true;

        return TryGetCollectionElementType(type, out _);
    }

    public override object? Denormalize(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return null;

        if (TryGetDictionaryTypes(type, out var keyType, out var valType))
            return DenormalizeDictionary(data, type, keyType, valType, format, context);

        if (TryGetCollectionElementType(type, out var elementType))
            return DenormalizeCollection(data, type, elementType, format, context);

        throw new NotNormalizableValueException($"Type \"{type.FullName}\" is not a supported collection or dictionary.");
    }

    private object DenormalizeDictionary(
        object data,
        Type targetType,
        Type keyType,
        Type valType,
        string? format,
        SerializationContext? context)
    {
        var dictInstanceType = targetType.IsInterface || targetType.IsAbstract
            ? typeof(Dictionary<,>).MakeGenericType(keyType, valType)
            : targetType;

        var dict = (IDictionary)Activator.CreateInstance(dictInstanceType)!;

        if (data is IDictionary sourceDict)
        {
            foreach (DictionaryEntry entry in sourceDict)
            {
                var k = ConvertKey(entry.Key, keyType, format, context);
                var v = DenormalizeElement(entry.Value, valType, format, context);
                dict[k] = v;
            }
            return dict;
        }

        if (data is IEnumerable<KeyValuePair<string, object?>> kvpSeq)
        {
            foreach (var kvp in kvpSeq)
            {
                var k = ConvertKey(kvp.Key, keyType, format, context);
                var v = DenormalizeElement(kvp.Value, valType, format, context);
                dict[k] = v;
            }
            return dict;
        }

        throw NotNormalizableValueException.CreateForUnexpectedDataType(
            $"Expected a dictionary/object payload to denormalize into \"{targetType.Name}\".",
            data,
            [nameof(IDictionary)]);
    }

    private object DenormalizeCollection(
        object data,
        Type targetType,
        Type elementType,
        string? format,
        SerializationContext? context)
    {
        if (data is not IEnumerable enumerable || data is string || data is IDictionary)
        {
            throw NotNormalizableValueException.CreateForUnexpectedDataType(
                $"Expected an array/list payload to denormalize into \"{targetType.Name}\".",
                data,
                [nameof(IEnumerable)]);
        }

        var items = new List<object?>();
        foreach (var rawItem in enumerable)
            items.Add(DenormalizeElement(rawItem, elementType, format, context));

        if (targetType.IsArray)
        {
            var array = Array.CreateInstance(elementType, items.Count);
            for (var i = 0; i < items.Count; i++)
                array.SetValue(items[i], i);
            return array;
        }

        if (targetType.IsGenericType && targetType.GetGenericTypeDefinition() is var def &&
            (def == typeof(HashSet<>) || def == typeof(ISet<>) || def == typeof(IReadOnlySet<>)))
        {
            var setType = typeof(HashSet<>).MakeGenericType(elementType);
            var set = Activator.CreateInstance(setType)!;
            var addMethod = setType.GetMethod("Add")!;
            foreach (var item in items)
                addMethod.Invoke(set, [item]);
            return set;
        }

        var listType = typeof(List<>).MakeGenericType(elementType);
        var list = (IList)Activator.CreateInstance(listType)!;
        foreach (var item in items)
            list.Add(item);

        if (targetType.IsAssignableFrom(listType))
            return list;

        return Activator.CreateInstance(targetType, list)
            ?? throw new NotNormalizableValueException($"Cannot instantiate collection type \"{targetType.FullName}\".");
    }

    private object ConvertKey(object? rawKey, Type keyType, string? format, SerializationContext? context)
    {
        if (rawKey is null)
            throw new NotNormalizableValueException("Dictionary key cannot be null.");

        if (keyType == typeof(string))
            return Convert.ToString(rawKey, CultureInfo.InvariantCulture)!;

        if (Denormalizer is not null && Denormalizer.SupportsDenormalization(rawKey, keyType, format, context))
            return Denormalizer.Denormalize(rawKey, keyType, format, context)!;

        return Convert.ChangeType(rawKey, keyType, CultureInfo.InvariantCulture)!;
    }

    private object? DenormalizeElement(object? rawValue, Type targetType, string? format, SerializationContext? context)
    {
        if (rawValue is null)
            return null;

        if (targetType == typeof(object))
            return rawValue;

        if (Denormalizer is not null && Denormalizer.SupportsDenormalization(rawValue, targetType, format, context))
            return Denormalizer.Denormalize(rawValue, targetType, format, context);

        if (targetType.IsInstanceOfType(rawValue))
            return rawValue;

        var nonNull = Nullable.GetUnderlyingType(targetType) ?? targetType;
        return Convert.ChangeType(rawValue, nonNull, CultureInfo.InvariantCulture);
    }

    private static bool TryGetDictionaryTypes(Type type, out Type keyType, out Type valueType)
    {
        if (type.IsGenericType)
        {
            var def = type.GetGenericTypeDefinition();
            if (def == typeof(Dictionary<,>) ||
                def == typeof(IDictionary<,>) ||
                def == typeof(IReadOnlyDictionary<,>))
            {
                var args = type.GetGenericArguments();
                keyType = args[0];
                valueType = args[1];
                return true;
            }
        }

        foreach (var iface in type.GetInterfaces())
        {
            if (iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(IDictionary<,>))
            {
                var args = iface.GetGenericArguments();
                keyType = args[0];
                valueType = args[1];
                return true;
            }
        }

        keyType = typeof(object);
        valueType = typeof(object);
        return false;
    }

    private static bool TryGetCollectionElementType(Type type, out Type elementType)
    {
        if (type.IsArray)
        {
            elementType = type.GetElementType()!;
            return true;
        }

        if (type.IsGenericType)
        {
            var def = type.GetGenericTypeDefinition();
            if (def == typeof(List<>) ||
                def == typeof(IList<>) ||
                def == typeof(ICollection<>) ||
                def == typeof(IEnumerable<>) ||
                def == typeof(IReadOnlyList<>) ||
                def == typeof(IReadOnlyCollection<>) ||
                def == typeof(HashSet<>) ||
                def == typeof(ISet<>) ||
                def == typeof(IReadOnlySet<>))
            {
                elementType = type.GetGenericArguments()[0];
                return true;
            }
        }

        elementType = typeof(object);
        return false;
    }
}
