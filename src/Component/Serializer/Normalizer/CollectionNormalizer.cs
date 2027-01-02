using System.Collections;
using System.Globalization;
using Orchestra.Component.Serializer.Encoder;
using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Normalizer;

public sealed class CollectionNormalizer : AbstractNormalizer
{
    public const string AsCollectionKey = "as_collection";

    public override IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format) =>
        new Dictionary<Type, bool> { [typeof(IEnumerable)] = false };

    public override bool SupportsNormalization(object? data, string? format = null, SerializationContext? context = null) =>
        data is IEnumerable and not string and not byte[];

    public override bool SupportsDenormalization(object? data, Type type, string? format = null, SerializationContext? context = null) =>
        type != typeof(string) &&
        type != typeof(byte[]) &&
        (type.IsArray || TryGetDictionaryTypes(type, out _, out _) || TryGetEnumerableElementType(type, out _));

    public override object? Normalize(object? data, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return null;

        var effectiveContext = MergeContext(context);
        var normalizer = Normalizer ?? this;

        if (data is IDictionary dict)
        {
            var result = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (DictionaryEntry entry in dict)
            {
                if (entry.Key is null)
                    continue;

                var key = Convert.ToString(entry.Key, CultureInfo.InvariantCulture)!;
                var val = entry.Value is null ? null : normalizer.Normalize(entry.Value, format, effectiveContext);
                if (val is null && effectiveContext.SkipNullValues)
                    continue;

                result[key] = val;
            }
            return result;
        }

        if (data is IEnumerable enumerable)
        {
            var list = new List<object?>();
            foreach (var item in enumerable)
            {
                list.Add(item is null ? null : normalizer.Normalize(item, format, effectiveContext));
            }
            return list;
        }

        throw new InvalidArgumentException($"Expected IEnumerable, got \"{data.GetType().FullName}\".");
    }

    public override object? Denormalize(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return null;

        var effectiveContext = MergeContext(context);
        var denormalizer = Denormalizer ?? this;

        if (TryGetDictionaryTypes(type, out var keyType, out var valType))
        {
            var dictInstanceType = type.IsInterface || type.IsAbstract
                ? typeof(Dictionary<,>).MakeGenericType(keyType, valType)
                : type;

            var dictInstance = (IDictionary)Activator.CreateInstance(dictInstanceType)!;

            if (data is IDictionary rawDict)
            {
                foreach (DictionaryEntry entry in rawDict)
                {
                    if (entry.Key is null)
                        continue;

                    var convertedKey = ConvertDictionaryKey(entry.Key, keyType, denormalizer, format, effectiveContext);
                    var convertedValue = entry.Value is null
                        ? null
                        : denormalizer.Denormalize(entry.Value, valType, format, effectiveContext);

                    dictInstance[convertedKey] = convertedValue;
                }
                return dictInstance;
            }

            if (data is IEnumerable<KeyValuePair<string, object?>> kvpSeq)
            {
                foreach (var kvp in kvpSeq)
                {
                    var convertedKey = ConvertDictionaryKey(kvp.Key, keyType, denormalizer, format, effectiveContext);
                    var convertedValue = kvp.Value is null
                        ? null
                        : denormalizer.Denormalize(kvp.Value, valType, format, effectiveContext);

                    dictInstance[convertedKey] = convertedValue;
                }
                return dictInstance;
            }

            throw NotNormalizableValueException.CreateForUnexpectedDataType(
                $"Expected map/dictionary to denormalize into \"{type.FullName}\", got \"{data.GetType().FullName}\".",
                data,
                [type.FullName ?? type.Name]);
        }

        if (TryGetEnumerableElementType(type, out var elementType))
        {
            IEnumerable rawItems;
            if (data is IEnumerable seq and not string and not IDictionary)
            {
                rawItems = seq;
            }
            else if (string.Equals(format, XmlEncoder.Format, StringComparison.OrdinalIgnoreCase) ||
                     effectiveContext.Get<bool>(AsCollectionKey, false))
            {
                // XML collapses single-element repeated tags into a scalar or single dictionary
                rawItems = new object?[] { data };
            }
            else
            {
                throw NotNormalizableValueException.CreateForUnexpectedDataType(
                    $"Expected sequence/array to denormalize into \"{type.FullName}\", got \"{data.GetType().FullName}\".",
                    data,
                    [type.FullName ?? type.Name]);
            }

            var items = new List<object?>();
            foreach (var rawItem in rawItems)
            {
                items.Add(rawItem is null ? null : denormalizer.Denormalize(rawItem, elementType, format, effectiveContext));
            }

            if (type.IsArray)
            {
                var array = Array.CreateInstance(elementType, items.Count);
                for (int i = 0; i < items.Count; i++)
                    array.SetValue(items[i], i);
                return array;
            }

            if (IsSetType(type))
            {
                var setType = typeof(HashSet<>).MakeGenericType(elementType);
                var setInstance = Activator.CreateInstance(setType)!;
                var addMethod = setType.GetMethod("Add")!;
                foreach (var item in items)
                    addMethod.Invoke(setInstance, [item]);
                return setInstance;
            }

            var listType = typeof(List<>).MakeGenericType(elementType);
            var listInstance = (IList)Activator.CreateInstance(listType)!;
            foreach (var item in items)
                listInstance.Add(item);

            if (type.IsAssignableFrom(listType))
                return listInstance;

            return Activator.CreateInstance(type, listInstance)
                ?? throw new NotNormalizableValueException($"Cannot instantiate collection type \"{type.FullName}\".");
        }

        throw new InvalidArgumentException($"Unsupported collection target type \"{type.FullName}\".");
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

    private static bool TryGetEnumerableElementType(Type type, out Type elementType)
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

    private static bool IsSetType(Type type) =>
        type.IsGenericType &&
        (type.GetGenericTypeDefinition() == typeof(HashSet<>) ||
         type.GetGenericTypeDefinition() == typeof(ISet<>) ||
         type.GetGenericTypeDefinition() == typeof(IReadOnlySet<>));

    private static object ConvertDictionaryKey(
        object key,
        Type keyType,
        IDenormalizer denormalizer,
        string? format,
        SerializationContext context)
    {
        if (keyType.IsInstanceOfType(key))
            return key;

        if (keyType == typeof(string))
            return Convert.ToString(key, CultureInfo.InvariantCulture)!;

        if (denormalizer.SupportsDenormalization(key, keyType, format, context))
            return denormalizer.Denormalize(key, keyType, format, context)!;

        return Convert.ChangeType(key, keyType, CultureInfo.InvariantCulture);
    }
}
