using System.Collections;

namespace Orchestra.Contracts.Serializer;

public delegate object? CircularReferenceHandler(object circularObject, string? format, SerializationContext context);

public delegate object? MaxDepthHandler(object? attributeValue, object parentObject, string attributeName, string? format, SerializationContext context);

public sealed class SerializationContext : IDictionary<string, object?>
{
    public const string GroupsKey = "groups";
    public const string EnableMaxDepthKey = "enable_max_depth";
    public const string CircularReferenceLimitKey = "circular_reference_limit";
    public const string CircularReferenceHandlerKey = "circular_reference_handler";
    public const string MaxDepthHandlerKey = "max_depth_handler";
    public const string SkipNullValuesKey = "skip_null_values";
    public const string AllowExtraAttributesKey = "allow_extra_attributes";
    public const string DateTimeFormatKey = "datetime_format";
    public const string IgnoredAttributesKey = "ignored_attributes";
    public const string JsonWriteIndentedKey = "json_write_indented";
    public const string SerializeEnumsAsIntegersKey = "serialize_enums_as_integers";
    public const string CollectDenormalizationErrorsKey = "collect_denormalization_errors";
    public const string DisableTypeEnforcementKey = "disable_type_enforcement";
    public const string DefaultConstructorArgumentsKey = "default_constructor_arguments";
    public const string PreserveEmptyObjectsKey = "preserve_empty_objects";

    private readonly Dictionary<string, object?> _values;

    public Dictionary<object, int> CircularReferenceCounts { get; }
    public Dictionary<string, int> AttributeDepths { get; }

    public SerializationContext()
        : this(
            new Dictionary<string, object?>(StringComparer.Ordinal),
            new Dictionary<object, int>(ReferenceEqualityComparer.Instance),
            new Dictionary<string, int>(StringComparer.Ordinal))
    {
    }

    public SerializationContext(IDictionary<string, object?>? initialValues)
        : this(
            initialValues is not null
                ? new Dictionary<string, object?>(initialValues, StringComparer.Ordinal)
                : new Dictionary<string, object?>(StringComparer.Ordinal),
            new Dictionary<object, int>(ReferenceEqualityComparer.Instance),
            new Dictionary<string, int>(StringComparer.Ordinal))
    {
    }

    private SerializationContext(
        Dictionary<string, object?> values,
        Dictionary<object, int> circularReferenceCounts,
        Dictionary<string, int> attributeDepths)
    {
        _values = values;
        CircularReferenceCounts = circularReferenceCounts;
        AttributeDepths = attributeDepths;
    }

    public IReadOnlyCollection<string>? Groups
    {
        get => Get<IReadOnlyCollection<string>>(GroupsKey);
        init => _values[GroupsKey] = value;
    }

    public bool EnableMaxDepth
    {
        get => Get<bool>(EnableMaxDepthKey, false);
        init => _values[EnableMaxDepthKey] = value;
    }

    public int CircularReferenceLimit
    {
        get => Get<int>(CircularReferenceLimitKey, 1);
        init => _values[CircularReferenceLimitKey] = value;
    }

    public CircularReferenceHandler? CircularReferenceHandler
    {
        get => Get<CircularReferenceHandler>(CircularReferenceHandlerKey);
        init => _values[CircularReferenceHandlerKey] = value;
    }

    public MaxDepthHandler? MaxDepthHandler
    {
        get => Get<MaxDepthHandler>(MaxDepthHandlerKey);
        init => _values[MaxDepthHandlerKey] = value;
    }

    public bool SkipNullValues
    {
        get => Get<bool>(SkipNullValuesKey, false);
        init => _values[SkipNullValuesKey] = value;
    }

    public bool AllowExtraAttributes
    {
        get => Get<bool>(AllowExtraAttributesKey, true);
        init => _values[AllowExtraAttributesKey] = value;
    }

    public string? DateTimeFormat
    {
        get => Get<string>(DateTimeFormatKey);
        init => _values[DateTimeFormatKey] = value;
    }

    public IReadOnlySet<string>? IgnoredAttributes
    {
        get => Get<IReadOnlySet<string>>(IgnoredAttributesKey);
        init => _values[IgnoredAttributesKey] = value;
    }

    public bool JsonWriteIndented
    {
        get => Get<bool>(JsonWriteIndentedKey, false);
        init => _values[JsonWriteIndentedKey] = value;
    }

    public bool SerializeEnumsAsIntegers
    {
        get => Get<bool>(SerializeEnumsAsIntegersKey, false);
        init => _values[SerializeEnumsAsIntegersKey] = value;
    }

    public bool CollectDenormalizationErrors
    {
        get => Get<bool>(CollectDenormalizationErrorsKey, false);
        init => _values[CollectDenormalizationErrorsKey] = value;
    }

    public bool DisableTypeEnforcement
    {
        get => Get<bool>(DisableTypeEnforcementKey, false);
        init => _values[DisableTypeEnforcementKey] = value;
    }

    public IReadOnlyDictionary<Type, IReadOnlyDictionary<string, object?>>? DefaultConstructorArguments
    {
        get => Get<IReadOnlyDictionary<Type, IReadOnlyDictionary<string, object?>>>(DefaultConstructorArgumentsKey);
        init => _values[DefaultConstructorArgumentsKey] = value;
    }

    public SerializationContext WithGroups(params string[] groups) =>
        WithGroups((IReadOnlyCollection<string>)groups);

    public SerializationContext WithGroups(IReadOnlyCollection<string> groups)
    {
        _values[GroupsKey] = groups;
        return this;
    }

    public SerializationContext WithoutGroups()
    {
        _values.Remove(GroupsKey);
        return this;
    }

    public SerializationContext Set(string key, object? value)
    {
        _values[key] = value;
        return this;
    }

    public T? Get<T>(string key, T? defaultValue = default)
    {
        if (_values.TryGetValue(key, out var raw))
        {
            if (raw is T typed)
                return typed;

            if (typeof(T) == typeof(bool) && raw is string s && bool.TryParse(s, out var parsedBool))
                return (T)(object)parsedBool;

            if (typeof(T) == typeof(int) && raw is IConvertible c)
                return (T)(object)c.ToInt32(System.Globalization.CultureInfo.InvariantCulture);

            if (typeof(T) == typeof(char) && raw is string cs && cs.Length == 1)
                return (T)(object)cs[0];
        }

        return defaultValue;
    }

    public SerializationContext Merge(SerializationContext? overrideContext)
    {
        if (overrideContext is null)
            return this;

        if (overrideContext.Count == 0 &&
            overrideContext.CircularReferenceCounts.Count == 0 &&
            overrideContext.AttributeDepths.Count == 0)
        {
            return this;
        }

        var merged = new Dictionary<string, object?>(_values, StringComparer.Ordinal);
        foreach (var (k, v) in overrideContext._values)
            merged[k] = v;

        var refCounts = overrideContext.CircularReferenceCounts.Count > 0 || CircularReferenceCounts.Count == 0
            ? overrideContext.CircularReferenceCounts
            : CircularReferenceCounts;

        var depths = overrideContext.AttributeDepths.Count > 0 || AttributeDepths.Count == 0
            ? overrideContext.AttributeDepths
            : AttributeDepths;

        return new SerializationContext(merged, refCounts, depths);
    }

    public SerializationContext CloneForChild(string attributeName)
    {
        var childValues = new Dictionary<string, object?>(_values, StringComparer.Ordinal);
        var childDepths = new Dictionary<string, int>(AttributeDepths, StringComparer.Ordinal)
        {
            [attributeName] = AttributeDepths.GetValueOrDefault(attributeName, 0) + 1
        };

        return new SerializationContext(childValues, CircularReferenceCounts, childDepths);
    }

    #region IDictionary<string, object?>

    public object? this[string key]
    {
        get => _values[key];
        set => _values[key] = value;
    }

    public ICollection<string> Keys => _values.Keys;
    public ICollection<object?> Values => _values.Values;
    public int Count => _values.Count;
    public bool IsReadOnly => false;

    public void Add(string key, object? value) => _values.Add(key, value);
    public bool ContainsKey(string key) => _values.ContainsKey(key);
    public bool Remove(string key) => _values.Remove(key);
    public bool TryGetValue(string key, out object? value) => _values.TryGetValue(key, out value);
    public void Add(KeyValuePair<string, object?> item) => ((ICollection<KeyValuePair<string, object?>>)_values).Add(item);
    public void Clear() => _values.Clear();
    public bool Contains(KeyValuePair<string, object?> item) => ((ICollection<KeyValuePair<string, object?>>)_values).Contains(item);
    public void CopyTo(KeyValuePair<string, object?>[] array, int arrayIndex) => ((ICollection<KeyValuePair<string, object?>>)_values).CopyTo(array, arrayIndex);
    public bool Remove(KeyValuePair<string, object?> item) => ((ICollection<KeyValuePair<string, object?>>)_values).Remove(item);
    public IEnumerator<KeyValuePair<string, object?>> GetEnumerator() => _values.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => _values.GetEnumerator();

    #endregion
}
